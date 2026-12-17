namespace AppShell.Avalonia.Tests.Navigation.Panes;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Panes;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.Regions;

public sealed class PaneSelectionTests
{
    [AvaloniaFact]
    public void SelectHidden_KeepsVisibleDestination()
    {
        // Arrange
        var root = new Panel { Width = 450, Height = 300 };
        var first = new Border();
        var last = new Border { IsVisible = false };
        Pane.SetIsPrimary(first, true);
        Pane.SetMinSharedWidth(last, 700);
        root.Children.Add(first);
        root.Children.Add(last);
        var window = PaneTests.Show(root);
        try
        {
            // Act
            Pane.GetState(last)!.Select();
            Dispatcher.UIThread.RunJobs();

            // Assert
            last.IsVisible.Should().BeFalse();
            first.IsEffectivelyVisible.Should().BeTrue();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Region_HiddenByApplication_DoesNotLeaveRootBlank()
    {
        // Arrange
        await using var f = new RegionFixture();
        var primary = new Border();
        Pane.SetIsPrimary(primary, true);
        f.Layout.Children.Add(primary);
        f.Host.IsVisible = false;
        Pane.SetMinSharedWidth(f.Host, 900);
        Dispatcher.UIThread.RunJobs();
        primary.IsEffectivelyVisible.Should().BeTrue();

        // Act
        var result = await f.Reader.PushAsync(new ShellPageRequest("detail")).WaitAsync(RegionFixture.Timeout);
        Dispatcher.UIThread.RunJobs();

        // Assert
        result.Should().Be(NavigationResult.Completed);
        primary.IsEffectivelyVisible.Should().BeTrue();
        f.Host.IsEffectivelyVisible.Should().BeFalse();
    }

    [AvaloniaFact]
    public void Selection_DynamicRemovalDuringNotification_DoesNotThrow()
    {
        // Arrange
        var panel = new Panel { Width = 500 };
        var main = new Border();
        var one = new Border();
        var two = new Border();
        Pane.SetIsPrimary(main, true);
        Pane.SetMinSharedWidth(one, 700);
        Pane.SetMinSharedWidth(two, 720);
        panel.Children.Add(main);
        panel.Children.Add(one);
        panel.Children.Add(two);
        var window = PaneTests.Show(panel);
        try
        {
            var state = Pane.GetState(one)!;
            state.PropertyChanged += (_, _) =>
            {
                if (state.IsSelected && panel.Children.Contains(two))
                {
                    panel.Children.Remove(two);
                }
            };
            // Act
            Action select = state.Select;

            // Assert
            select.Should().NotThrow();
            one.IsVisible.Should().BeTrue();
            main.IsVisible.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Siblings_BackPrefersLatestSelection()
    {
        // Arrange
        var root = new Panel();
        var main = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        Pane.SetIsPrimary(main, true);
        root.Children.Add(main);
        var left = AddNested(main, 0);
        var right = AddNested(main, 1);
        var window = PaneTests.Show(root);
        try
        {
            Pane.GetState(right)!.Select();
            Pane.GetState(left)!.Select();
            // Act
            Pane.GetGroup(root)!.BackCommand.Execute(null);

            // Assert
            (left.IsVisible, right.IsVisible).Should().Be((false, true));
        }
        finally
        {
            window.Close();
        }
    }

    private static Border AddNested(Grid holder, int column)
    {
        var panel = new Panel { Width = 300 };
        Grid.SetColumn(panel, column);
        var main = new Border();
        var detail = new Border();
        Pane.SetIsPrimary(main, true);
        Pane.SetMinSharedWidth(detail, 800);
        panel.Children.Add(main);
        panel.Children.Add(detail);
        holder.Children.Add(panel);
        return detail;
    }

    [AvaloniaFact]
    public async Task Back_WhenEntireGroupIsHidden_ShouldBubble()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var body = new Panel();
        var first = new Border();
        var second = new Border();
        Pane.SetIsPrimary(first, true);
        Pane.SetMinSharedWidth(second, 900);
        body.Children.Add(first);
        body.Children.Add(second);
        var page = (ContentPage)f.Section.CurrentPage!;
        page.Content = body;
        AppShell.SetBackHandler(page, Pane.GetGroup(body)!.BackCommand);
        Dispatcher.UIThread.RunJobs();
        Pane.GetState(second)!.Select();
        body.IsVisible = false;
        Dispatcher.UIThread.RunJobs();

        // Act
        var result = await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(4));

        // Assert
        (result, Pane.GetState(second)!.IsSelected).Should().Be((NavigationResult.NoHistory, true));
    }

    [AvaloniaFact]
    public void Selection_ReentrantChange_PublishesOnlyConsistentState()
    {
        // Arrange
        var group = new PaneGroup();
        var first = group.Add(600);
        var second = group.Add(700);
        var states = new List<int>();
        first.PropertyChanged += (_, _) =>
        {
            states.Add(new[] { group.Primary, first, second }.Count(pane => pane.IsSelected));
            if (first.IsSelected)
            {
                second.Select();
            }
        };

        // Act
        first.Select();

        // Assert
        states.Should().NotBeEmpty().And.OnlyContain(count => count == 1);
        second.IsSelected.Should().BeTrue();
        first.IsSelected.Should().BeFalse();
    }

    [AvaloniaFact]
    public void HideSelectedPanel_FallsBackToVisibleRoot()
    {
        // Arrange
        var root = new Panel { Width = 450, Height = 300 };
        var first = new Border();
        var last = new Border();
        Pane.SetIsPrimary(first, true);
        Pane.SetMinSharedWidth(last, 700);
        root.Children.Add(first);
        root.Children.Add(last);
        var window = PaneTests.Show(root);
        try
        {
            Pane.GetState(last)!.Select();
            first.IsVisible.Should().BeFalse();

            // Act
            last.IsVisible = false;

            // Assert
            first.IsEffectivelyVisible.Should().BeTrue();
            Pane.GetGroup(root)!.BackCommand.CanExecute(null).Should().BeFalse();
            last.IsVisible = true;
            last.IsVisible.Should().BeFalse();
            Pane.GetState(last)!.Select();
            last.IsVisible.Should().BeTrue();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task RestorePrimaryVisibility_ReenablesBackAndKeepsCurrentSelection()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var body = new Panel();
        var first = new Border { IsVisible = false };
        var detail = new Border();
        Pane.SetIsPrimary(first, true);
        Pane.SetMinSharedWidth(detail, 1800);
        body.Children.Add(first);
        body.Children.Add(detail);
        var page = (ContentPage)f.Section.CurrentPage!;
        page.Content = body;
        AppShell.SetBackHandler(page, Pane.GetGroup(body)!.BackCommand);
        Dispatcher.UIThread.RunJobs();
        Pane.GetState(detail)!.Select();
        var navigation = f.Session.Navigation;
        navigation.CanGoBack.Should().BeFalse();

        // Act
        first.IsVisible = true;
        Dispatcher.UIThread.RunJobs();

        // Assert
        detail.IsEffectivelyVisible.Should().BeTrue();
        first.IsEffectivelyVisible.Should().BeFalse();
        navigation.Current.CanGoBack.Should().BeTrue();
        (await navigation.GoBackAsync().WaitAsync(PageScopeNavigationFixture.Timeout))
            .Should().Be(NavigationResult.Completed);
        first.IsEffectivelyVisible.Should().BeTrue();
    }

    [AvaloniaFact]
    public void AddHiddenPrimaryToMeasuredPanel_ShowsAnAvailableCompanion()
    {
        // Arrange
        var body = new Panel { Width = 400, Height = 350 };
        var window = PaneTests.Show(body);
        try
        {
            var primary = new Border { IsVisible = false };
            var detail = new Border();
            Pane.SetIsPrimary(primary, true);
            Pane.SetMinSharedWidth(detail, 600);

            // Act
            body.Children.Add(detail);
            body.Children.Add(primary);
            Dispatcher.UIThread.RunJobs();

            // Assert
            detail.IsEffectivelyVisible.Should().BeTrue();
            Pane.GetState(detail)!.IsSelected.Should().BeTrue();
            Pane.GetGroup(body)!.BackCommand.CanExecute(null).Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }
}
