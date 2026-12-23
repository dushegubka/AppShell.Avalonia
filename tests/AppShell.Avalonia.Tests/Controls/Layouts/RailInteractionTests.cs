namespace AppShell.Avalonia.Tests.Controls.Layouts;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Automation;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Platform;

public sealed class RailInteractionTests
{
    [AvaloniaTheory]
    [InlineData(PointerType.Touch)]
    [InlineData(PointerType.Pen)]
    public async Task Overlay_ContactOpensGroupedRailWithoutChangingPage(PointerType type)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Main.Header = "Notifications";
        f.Other.Group = new SectionGroup { Header = "Workspace" };
        f.Shell.NavigationLayouts.Add(Layout(SplitViewDisplayMode.Overlay));
        f.Resize(390);
        f.DisableRailTransitions();
        var page = f.Main.CurrentPage!;
        var originalWidth = page.Bounds.Width;
        var toggle = f.RailToggle;
        var point = toggle.TranslatePoint(new Rect(toggle.Bounds.Size).Center, f.Window)!.Value;
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);

        // Act
        if (type == PointerType.Touch)
        {
            using var touch = f.Window.TouchBegin(point);
            f.Window.TouchEnd(touch, point);
        }
        else
        {
            PenInput.Drag(f.Window, point, default);
        }

        f.Resize(390);

        // Assert
        var split = toggle.GetVisualAncestors().OfType<SplitView>().First();
        split.IsPaneOpen.Should().BeTrue();
        ((Border)split.Pane!).Bounds.Width.Should().BeApproximately(240, 1);
        f.Main.CurrentPage.Should().BeSameAs(page);
        page.Bounds.Width.Should().Be(originalWidth);
    }

    [AvaloniaTheory]
    [InlineData(SplitViewDisplayMode.Inline, 1, true)]
    [InlineData(SplitViewDisplayMode.Overlay, 2, false)]
    public async Task Back_OverlayClosesBeforePage_InlineDoesNotIntercept(SplitViewDisplayMode mode, int depth,
        bool open)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(Layout(mode));
        f.Resize(900);
        await f.Session.Navigation.PushAsync(new ShellPageRequest("editor")).WaitAsync(TimeSpan.FromSeconds(2));
        ClickToggle(f);

        // Act
        var result = await f.Session.Navigation.GoBackAsync().WaitAsync(TimeSpan.FromSeconds(2));
        f.Resize(900);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        f.Main.StackDepth.Should().Be(depth);
        f.Shell.IsRailExpanded.Should().Be(open);
    }

    [AvaloniaFact]
    public async Task Toggle_TwoWayBindingSupportsNativeDismissAndKeepsListening()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(Layout(SplitViewDisplayMode.Overlay));
        var external = new ToggleButton { IsChecked = false };
        f.Shell[!!AppShell.IsRailExpandedProperty] = external[!!ToggleButton.IsCheckedProperty];
        f.Resize(900);
        var button = f.RailToggle;
        var original = AutomationProperties.GetName(button);

        // Act
        ClickToggle(f);
        var opened = external.IsChecked;
        var expandedTitle = AutomationProperties.GetName(button);
        var point = f.Shell.TranslatePoint(new Point(700, 300), f.Window)!.Value;
        f.Window.MouseDown(point, MouseButton.Left);
        f.Window.MouseUp(point, MouseButton.Left);
        f.Resize(900);
        var dismissed = !f.Shell.IsRailExpanded && external.IsChecked is false;
        external.IsChecked = true;
        f.Resize(900);

        // Assert
        opened.Should().BeTrue();
        expandedTitle.Should().NotBeNullOrEmpty().And.NotBe(original);
        dismissed.Should().BeTrue();
        button.GetVisualAncestors().OfType<SplitView>().First().IsPaneOpen.Should().BeTrue();
        f.Shell.IsRailExpanded.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Overlay_WhenGuardVetoesSelection_DoesNotCloseUntilCommitted()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(Layout(SplitViewDisplayMode.Overlay));
        f.Other.Group = new SectionGroup { Header = "Tools" };
        f.Resize(900);
        var permission = new ToggleButton { IsChecked = false };
        await f.Session.Navigation.PushAsync(new ShellPageContent("draft", CanLeaveAsync: _ =>
            ValueTask.FromResult(permission.IsChecked == true))).WaitAsync(TimeSpan.FromSeconds(2));
        ClickToggle(f);
        var id = new global::AppShell.Avalonia.Navigation.Sections.ShellSectionId("team");

        // Act
        var rejected = await f.Session.Navigation.SelectSectionAsync(id).WaitAsync(TimeSpan.FromSeconds(2));
        f.Resize(900);
        var stayed = f.Shell.IsRailExpanded && f.Shell.SelectedSection == f.Main;
        permission.IsChecked = true;
        var committed = await f.Session.Navigation.SelectSectionAsync(id).WaitAsync(TimeSpan.FromSeconds(2));
        f.Resize(900);

        // Assert
        rejected.Should().Be(NavigationResult.Rejected);
        stayed.Should().BeTrue();
        committed.Should().Be(NavigationResult.Completed);
        f.Shell.IsRailExpanded.Should().BeFalse();
        f.Shell.SelectedSection.Should().BeSameAs(f.Other);
        f.Shell.NavigationTree.Last().IsActive.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Escape_AfterKeyboardToggle_CollapsesOnlyTheOverlay(bool handleSystemBack)
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(Layout(SplitViewDisplayMode.Overlay));
        f.Resize(900);
        f.Shell.HandleSystemBack = handleSystemBack;
        var button = f.RailToggle;
        button.Focus(NavigationMethod.Tab).Should().BeTrue();
        f.Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        f.Resize(900);
        var expanded = f.Shell.IsRailExpanded;

        // Act
        f.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
        f.Resize(900);

        // Assert
        expanded.Should().BeTrue();
        f.Shell.IsRailExpanded.Should().BeFalse();
        button.IsFocused.Should().BeTrue();
        f.Shell.ShellNavigation.CanGoBack.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Rail_WithoutExpansionOptions_PreservesTheExistingMenuAndHasNoButton()
    {
        // Arrange
        await using var f = new LayoutFixture();
        f.Shell.NavigationLayouts.Add(new NavigationLayout
        {
            Menu = NavigationMenu.Rail, Placement = Dock.Left, Width = 84, Labels = NavigationLabels.Always
        });

        // Act
        f.Resize(900);

        // Assert
        f.Shell.GetVisualDescendants().OfType<Button>().Should()
            .NotContain(b => b.Name == "PART_RailToggle" && b.IsEffectivelyVisible);
        f.Main.Bounds.Width.Should().BeApproximately(816, 1);
        f.Shell.GetVisualDescendants().OfType<TextBlock>().Should()
            .Contain(t => t.IsEffectivelyVisible && t.Text == "Mail");
    }

    private static NavigationLayout Layout(SplitViewDisplayMode mode) => new()
    {
        Placement = Dock.Left, Menu = NavigationMenu.Rail, Width = 72, Labels = NavigationLabels.Never,
        ShowExpandButton = true, ExpandedWidth = 240, ExpansionMode = mode
    };

    private static void ClickToggle(LayoutFixture f)
    {
        f.RailToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        f.Resize(900);
    }
}
