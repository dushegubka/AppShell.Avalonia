namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed class RailOverlayTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SystemBack_RespectsTheShellPolicyWhileOverlayIsOpen(bool handleBack)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.HandleSystemBack = handleBack;
        Open(f);
        var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);

        // Act
        f.Window.RaiseEvent(back);
        f.Resize(960);

        // Assert
        back.Handled.Should().Be(handleBack);
        f.Shell.IsRailExpanded.Should().Be(!handleBack);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OutsideClick_ClosesOverlayWithoutInvokingUnderlyingPageButton(bool handleSystemBack)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.HandleSystemBack = handleSystemBack;
        var action = new Button
            { Content = "Delete", HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Center };
        var calls = 0;
        action.Click += (_, _) => calls++;
        ((ContentPage)f.Main.Content!).Content = action;
        Open(f);
        var width = f.Main.Bounds.Width;
        var position = action.TranslatePoint(new Rect(action.Bounds.Size).Center, f.Window)!.Value;
        position.X.Should().BeGreaterThan(f.Shell.TranslatePoint(new Point(240, 0), f.Window)!.Value.X);

        // Act
        f.Window.MouseDown(position, MouseButton.Left);
        f.Window.MouseUp(position, MouseButton.Left);
        f.Resize(960);

        // Assert
        width.Should().BeApproximately(888, 1);
        calls.Should().Be(0);
        f.Shell.IsRailExpanded.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task OpeningDrawerWhileRailIsExpanded_LeavesTheNewDrawerInteractive()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var action = new Button { Content = "Save" };
        var drawer = new DrawerPage
        {
            DrawerPlacement = DrawerPlacement.Right, DrawerLength = 180, Drawer = action,
            DrawerLayoutBehavior = DrawerLayoutBehavior.Overlay
        };
        f.Shell.Drawers.Add(drawer);
        var calls = 0;
        action.Click += (_, _) => calls++;
        Open(f);

        // Act
        drawer.IsOpen = true;
        f.Resize(960);
        var point = action.TranslatePoint(new Rect(action.Bounds.Size).Center, f.Window)!.Value;
        f.Window.MouseDown(point, MouseButton.Left);
        f.Window.MouseUp(point, MouseButton.Left);
        f.Resize(960);

        // Assert
        calls.Should().Be(1);
        drawer.IsOpen.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Reselect_WhenEditorRefusesReset_KeepsTheRailAndPage()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.ResetOnReselect = true;
        Open(f);
        var checkedOnce = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await f.Session.Navigation.PushAsync(new ShellPageContent("draft", CanLeaveAsync: _ =>
        {
            checkedOnce.TrySetResult();
            return ValueTask.FromResult(false);
        })).WaitAsync(TimeSpan.FromSeconds(2));
        f.Resize(960);
        var tab = f.Shell.ContainerFromIndex(0)!;
        var point = tab.TranslatePoint(new Point(18, 18), f.Window)!.Value;

        // Act
        f.Window.MouseDown(point, MouseButton.Left);
        f.Window.MouseUp(point, MouseButton.Left);
        await checkedOnce.Task.WaitAsync(TimeSpan.FromSeconds(2));
        f.Resize(960);

        // Assert
        f.Main.StackDepth.Should().Be(2);
        f.Shell.IsRailExpanded.Should().BeTrue();
        f.Shell.SelectedSection.Should().BeSameAs(f.Main);
    }

    private static void Open(LayoutFixture f)
    {
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Placement = Dock.Left, Menu = NavigationMenu.Rail, Width = 72, ShowExpandButton = true,
            ExpandedWidth = 240, ExpansionMode = SplitViewDisplayMode.Overlay
        });
        f.Resize(960);
        f.DisableRailTransitions();
        f.Shell.IsRailExpanded = true;
        f.Resize(960);
    }
}
