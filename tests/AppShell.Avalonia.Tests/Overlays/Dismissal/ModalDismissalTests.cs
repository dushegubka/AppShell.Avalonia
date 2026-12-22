namespace AppShell.Avalonia.Tests.Overlays.Dismissal;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Controls.Primitives;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Tests.Overlays.Dismissal.Support;

public sealed class ModalDismissalTests
{
    [AvaloniaFact]
    public async Task Dialog_ShellDefaultsAndViewOverride_FilterBeforeConsultingTheGuard()
    {
        // Arrange
        await using var fixture = new ModalDismissalFixture();
        fixture.Shell.Dialogs = new ModalOptions { DismissOn = ModalDismissal.Shortcut };
        fixture.Shell.Dialogs.DismissGestures.Add(KeyGesture.Parse("Ctrl+W"));
        var shown = fixture.Show(ModalPresentation.Dialog);
        await fixture.LayoutAsync();

        // Act
        fixture.Key(Key.Escape);
        await fixture.Session.Navigation.GoBackAsync();
        fixture.Host.Dialog!.DismissCommand.Execute(null);
        await fixture.LayoutAsync();

        // Assert
        fixture.Triggers.Should().BeEmpty();
        fixture.Host.Dialog!.ShowCloseButton.Should().BeFalse();
        fixture.Key(Key.W, KeyModifiers.Control);
        await fixture.LayoutAsync();
        fixture.Triggers.Should().Equal(ModalDismissTrigger.Shortcut);

        Modal.SetDismissOn(fixture.Editor, ModalDismissal.Escape | ModalDismissal.CloseButton);
        fixture.Host.Dialog!.ShowCloseButton.Should().BeTrue();
        fixture.Key(Key.W, KeyModifiers.Control);
        fixture.Key(Key.Escape);
        await fixture.LayoutAsync();
        fixture.Triggers.Should().Equal(ModalDismissTrigger.Shortcut, ModalDismissTrigger.Escape);
        fixture.Allow = true;
        fixture.Host.Dialog!.DismissCommand.Execute(null);
        await fixture.ExpectClosedAsync(shown);
        fixture.Triggers.Last().Should().Be(ModalDismissTrigger.CloseButton);
    }

    [AvaloniaFact]
    public async Task None_ExplicitCancelAndCommandRemainGuarded()
    {
        // Arrange
        await using var fixture = new ModalDismissalFixture();
        Modal.SetDismissOn(fixture.Editor, ModalDismissal.None);
        var shown = fixture.Show(ModalPresentation.Dialog);
        await fixture.LayoutAsync();

        // Act
        fixture.Window.RaiseEvent(new RoutedEventArgs(TopLevel.BackRequestedEvent));
        fixture.Key(Key.Escape);
        fixture.Context!.Cancel();
        await fixture.LayoutAsync();

        // Assert
        fixture.Triggers.Should().Equal(ModalDismissTrigger.Programmatic);
        shown.IsCompleted.Should().BeFalse();
        fixture.Allow = true;
        Modal.GetDismissCommand(fixture.Editor)!.Execute(null);
        await fixture.ExpectClosedAsync(shown);
        fixture.Triggers.Last().Should().Be(ModalDismissTrigger.Command);
    }

    [AvaloniaFact]
    public async Task AdaptiveModal_UsesDefaultsForTheCurrentSurface()
    {
        // Arrange
        await using var fixture = new ModalDismissalFixture();
        fixture.Shell.Dialogs = new ModalOptions { DismissOn = ModalDismissal.Backdrop };
        fixture.Shell.BottomSheets = new ModalOptions { DismissOn = ModalDismissal.Back };
        var shown = fixture.Show(new ModalPresentation.Adaptive(650, ModalPlacement.BottomSheet,
            ModalPlacement.Dialog));
        await fixture.LayoutAsync();

        // Act
        fixture.Touch(new Point(18, 30));
        await fixture.LayoutAsync();
        fixture.Window.Width = 480;
        await fixture.LayoutAsync();
        fixture.Key(Key.Escape);
        fixture.Allow = true;
        await fixture.Session.Navigation.GoBackAsync();

        // Assert
        await fixture.ExpectClosedAsync(shown);
        fixture.Triggers.Should().Equal(ModalDismissTrigger.Backdrop, ModalDismissTrigger.Back);
    }

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task CustomSheet_BackdropAndSwipeWorkIndependently(bool swipe, bool backdrop)
    {
        // Arrange
        await using var fixture = new ModalDismissalFixture();
        var drawer = fixture.Host.GetVisualDescendants().OfType<DrawerPage>().Single();
        var editor = fixture.Editor;
        drawer.Template = new FuncControlTemplate<DrawerPage>((_, _) =>
        {
            var background = new Border { Background = Brushes.Gray };
            Modal.SetIsBackdrop(background, true);
            var grip = new Thumb
                { Height = 48, Background = Brushes.Transparent, VerticalAlignment = VerticalAlignment.Top };
            AppShellOverlayHost.SetIsBottomSheetResizeHandle(grip, true);
            var surface = new Border
            {
                Background = Brushes.White, VerticalAlignment = VerticalAlignment.Bottom,
                Height = 240, Child = new Grid { Children = { editor, grip } }
            };
            Modal.SetIsSurface(surface, true);
            return new Grid { Children = { background, surface } };
        });
        var flags = (swipe ? ModalDismissal.Swipe : ModalDismissal.None) |
                    (backdrop ? ModalDismissal.Backdrop : ModalDismissal.None);
        Modal.SetDismissOn(fixture.Editor, flags);
        var shown = fixture.Show(ModalPresentation.BottomSheet);
        await fixture.LayoutAsync();

        // Act
        fixture.Touch(new Point(10, 340));
        await fixture.LayoutAsync();
        fixture.Touch(new Point(20, 20));
        await fixture.LayoutAsync();
        fixture.Touch(new Point(10, 320), swipe: true);
        await fixture.LayoutAsync();

        // Assert
        fixture.Triggers.Count.Should().Be((swipe ? 1 : 0) + (backdrop ? 1 : 0));
        fixture.Triggers.Contains(ModalDismissTrigger.Swipe).Should().Be(swipe);
        fixture.Triggers.Contains(ModalDismissTrigger.Backdrop).Should().Be(backdrop);
        shown.IsCompleted.Should().BeFalse();
        drawer.IsOpen.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task DefaultSheet_OnlyPermittedTouchDismisses(bool swipe, bool backdrop)
    {
        // Arrange
        await using var fixture = new ModalDismissalFixture();
        fixture.Host.ShowBottomSheetHandle = true;
        fixture.Shell.BottomSheets.DismissOn = swipe ? ModalDismissal.Swipe : ModalDismissal.Backdrop;
        var shown = fixture.Show(ModalPresentation.BottomSheet);
        await fixture.LayoutAsync();
        var drawer = fixture.Host.GetVisualDescendants().OfType<DrawerPage>().Single();
        var pane = drawer.GetVisualDescendants().OfType<Panel>()
            .Single(panel => panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView);
        pane.Transitions = null;
        await fixture.LayoutAsync();

        // Act
        fixture.Touch(new Point(20, 20));
        await fixture.LayoutAsync();
        var grip = drawer.GetVisualDescendants().OfType<Thumb>()
            .Single(AppShellOverlayHost.GetIsBottomSheetResizeHandle);
        fixture.Touch(grip.TranslatePoint(new Point(80, 20), fixture.Window)!.Value, swipe: true);
        await fixture.LayoutAsync();

        // Assert
        fixture.Triggers.Should().Equal(backdrop ? ModalDismissTrigger.Backdrop : ModalDismissTrigger.Swipe);
        drawer.IsOpen.Should().BeTrue();
        shown.IsCompleted.Should().BeFalse();
    }
}
