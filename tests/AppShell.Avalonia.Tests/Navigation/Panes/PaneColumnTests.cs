namespace AppShell.Avalonia.Tests.Navigation.Panes;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Panes;
using global::Avalonia.Controls;
using global::Avalonia;
using global::Avalonia.Headless.XUnit;

public sealed class PaneColumnTests
{
    [AvaloniaFact]
    public void CollapseAndRestore_PreservesSharedWidthAndContents()
    {
        // Arrange
        var group = new PaneGroup();
        var companion = group.Add(600);
        group.Resize(900);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,240") };
        var detail = new TextBox { Text = "draft" };
        Grid.SetColumn(detail, 1);
        PaneColumn.SetPane(detail, companion);
        var main = new Border();
        PaneColumn.SetPane(main, group.Primary);
        grid.ColumnDefinitions[0].MinWidth = 315;
        grid.Children.Add(main);
        grid.Children.Add(detail);
        var window = new Window { Width = 900, Height = 400 };
        window.Styles.Add(new global::AppShell.Avalonia.Themes.ShellTheme());
        window.Content = grid;
        try
        {
            window.Show();
            grid.ColumnDefinitions[1].Width = new GridLength(290);

            // Act
            group.Resize(400);
            detail.IsVisible.Should().BeFalse();
            companion.Select();
            main.IsVisible.Should().BeFalse();
            grid.ColumnDefinitions[1].Width.IsStar.Should().BeTrue();
            group.Resize(900);

            // Assert
            grid.ColumnDefinitions[1].Width.Value.Should().Be(290);
            main.IsVisible.Should().BeTrue();
            grid.ColumnDefinitions[0].MinWidth.Should().Be(315);
            detail.IsVisible.Should().BeTrue();
            detail.Text.Should().Be("draft");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void BoundWidth_UpdateWhileCollapsed_UsesCurrentWidthWhenSharedAgain()
    {
        // Arrange
        var grid = new Grid { Width = 900, ColumnDefinitions = new ColumnDefinitions("*,240") };
        var first = new Border();
        var last = new Border();
        var source = new ColumnDefinition(new GridLength(240));
        var width = ColumnDefinition.WidthProperty;
        using var binding = grid.ColumnDefinitions[1].Bind(width, source.GetObservable(width));
        Pane.SetIsPrimary(first, true);
        Pane.SetMinSharedWidth(last, 600);
        Grid.SetColumn(last, 1);
        grid.Children.Add(first);
        grid.Children.Add(last);
        var window = PaneTests.Show(grid);
        try
        {
            // Act
            grid.Width = 430;
            window.UpdateLayout();
            source.Width = new GridLength(286);
            grid.ColumnDefinitions[1].Width.Value.Should().Be(0);
            grid.Width = 900;
            window.UpdateLayout();

            // Assert
            grid.ColumnDefinitions[1].Width.Value.Should().Be(286);
            source.Width = new GridLength(312);
            grid.ColumnDefinitions[1].Width.Value.Should().Be(312);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Grid_ChangeColumn_AppliesConstraintsToCurrentColumn()
    {
        // Arrange
        var root = new Grid { Width = 450, ColumnDefinitions = new ColumnDefinitions("*,120,90") };
        var detail = new Border();
        var main = new Border();
        Pane.SetIsPrimary(main, true);
        Pane.SetMinSharedWidth(detail, 600);
        Grid.SetColumn(detail, 1);
        root.Children.Add(main);
        root.Children.Add(detail);
        var window = PaneTests.Show(root);
        try
        {
            root.ColumnDefinitions[1].Width.Value.Should().Be(0);
            // Act
            Grid.SetColumn(detail, 2);
            window.UpdateLayout();

            // Assert
            (root.ColumnDefinitions[1].Width.Value, root.ColumnDefinitions[2].Width.Value).Should().Be((120d, 0d));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReplaceDefinition_WhileCollapsed_ReleasesOldAndConstrainsNewColumn(bool replaceCollection)
    {
        // Arrange
        var root = new Grid { Width = 450, ColumnDefinitions = new ColumnDefinitions("*,120") };
        var detail = new Border();
        var main = new Border();
        Pane.SetIsPrimary(main, true);
        Pane.SetMinSharedWidth(detail, 600);
        Grid.SetColumn(detail, 1);
        root.Children.Add(main);
        root.Children.Add(detail);
        var previous = root.ColumnDefinitions[1];
        var window = PaneTests.Show(root);
        try
        {
            // Act
            if (replaceCollection)
            {
                root.ColumnDefinitions = new ColumnDefinitions("*,180");
            }
            else
            {
                root.ColumnDefinitions[1] = new ColumnDefinition(new GridLength(180));
            }

            window.UpdateLayout();

            // Assert
            previous.Width.Value.Should().Be(120);
            root.ColumnDefinitions[1].Width.Value.Should().Be(0);
            root.Width = 800;
            window.UpdateLayout();
            root.ColumnDefinitions[1].Width.Value.Should().Be(180);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void DetachCollapsedPane_RestoresOriginalColumnUntilReattached()
    {
        // Arrange
        var root = new Grid { Width = 450, ColumnDefinitions = new ColumnDefinitions("*,120") };
        var detail = new Border();
        var primary = new Border();
        Pane.SetIsPrimary(primary, true);
        Pane.SetMinSharedWidth(detail, 600);
        Grid.SetColumn(detail, 1);
        root.Children.Add(primary);
        root.Children.Add(detail);
        var window = PaneTests.Show(root);
        try
        {
            root.ColumnDefinitions[1].Width.Value.Should().Be(0);

            // Act
            window.Content = null;

            // Assert
            root.ColumnDefinitions[1].Width.Value.Should().Be(120);
            detail.IsVisible.Should().BeTrue();
            window.Content = root;
            window.UpdateLayout();
            root.ColumnDefinitions[1].Width.Value.Should().Be(0);
            detail.IsVisible.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }
}
