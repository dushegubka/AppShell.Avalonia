namespace AppShell.Avalonia.Tests.Themes;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Themes;

public sealed class ShellThemeTests
{
    [AvaloniaFact]
    public void StandaloneTheme_InputAndPickerParts_AreAvailable()
    {
        // Arrange
        var panel = new StackPanel();
        panel.Children.Add(new TextBox());
        panel.Children.Add(new DatePicker());
        panel.Children.Add(new TimePicker());
        panel.Children.Add(new NumericUpDown());
        var window = new Window { Width = 500, Height = 480 };
        window.Styles.Add(new ShellTheme());
        window.Content = panel;
        try
        {
            // Act
            window.Show();
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            // Assert
            var visuals = window.GetVisualDescendants().OfType<Control>().ToList();
            visuals.Count(control => control.Name == "PART_FlyoutButton").Should().Be(2);
            visuals.Should().Contain(control => control.Name == "PART_TextPresenter");
            visuals.Should().Contain(control => control.Name == "PART_Spinner");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(SplitViewDisplayMode.Inline, true, 180)]
    [InlineData(SplitViewDisplayMode.Overlay, true, 0)]
    [InlineData(SplitViewDisplayMode.CompactInline, false, 52)]
    [InlineData(SplitViewDisplayMode.CompactInline, true, 180)]
    [InlineData(SplitViewDisplayMode.CompactOverlay, true, 52)]
    [InlineData(SplitViewDisplayMode.CompactOverlay, false, 52)]
    public void SplitView_Mode_ReservesOnlyInlineSpace(SplitViewDisplayMode mode, bool open, double reserved)
    {
        // Arrange
        var workspace = new Border();
        var split = new SplitView
        {
            Pane = new Border(), Content = workspace, DisplayMode = mode, OpenPaneLength = 180,
            CompactPaneLength = 52, IsPaneOpen = open
        };
        var window = new Window { Width = 600, Height = 400 };
        window.Styles.Add(new ShellTheme());
        window.Content = split;
        try
        {
            // Act
            window.Show();
            window.UpdateLayout();

            // Assert
            workspace.Bounds.Width.Should().BeApproximately(600 - reserved, 1);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void OpenPicker_Flyout_AnchorsSelectedRowWithinPresenter(bool date)
    {
        // Arrange
        var window = new Window { Width = 600, Height = 800 };
        window.Styles.Add(new ShellTheme());
        window.Content = date ? new DatePicker() : new TimePicker();
        try
        {
            window.Show();
            window.UpdateLayout();
            var parts = window.GetVisualDescendants().OfType<Control>().ToList();
            var open = parts.OfType<Button>().Single(button => button.Name == "PART_FlyoutButton");
            var popup = parts.OfType<global::Avalonia.Controls.Primitives.Popup>().Single();

            // Act
            open.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();

            // Assert
            popup.IsOpen.Should().BeTrue();
            popup.VerticalOffset.Should().BeInRange(-300, 0);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Window_ThemeChanges_FillsContentSurface()
    {
        // Arrange
        var window = new Window { Width = 480, Height = 300 };
        window.Styles.Add(new ShellTheme());
        window.Content = new Border();
        try
        {
            window.Show();
            window.UpdateLayout();
            var host = window.GetVisualDescendants().OfType<global::Avalonia.Controls.Presenters.ContentPresenter>()
                .Single(item => item.TemplatedParent == window);

            // Act
            window.RequestedThemeVariant = global::Avalonia.Styling.ThemeVariant.Dark;
            var dark = host.Background;
            window.RequestedThemeVariant = global::Avalonia.Styling.ThemeVariant.Light;

            // Assert
            dark.Should().NotBeNull();
            host.Background.Should().BeSameAs(window.Background);
            host.Background.Should().NotBeSameAs(dark);
        }
        finally
        {
            window.Close();
        }
    }
}
