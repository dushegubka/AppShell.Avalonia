namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class BottomSheetMotionTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Close_RestoresInputBeforeExitAndCleansUpOnce(bool replace)
    {
        await using var fixture = new BottomSheetFixture();
        var transition = new Gate();
        fixture.Host.Resources["AppShell.Motion.BottomSheetTransition"] = transition;
        Assert.True(fixture.Opener.Focus());
        OverlayContext<int, int>? editor = null;
        var shown = fixture.Session.BottomSheets.ShowAsync<int, int>(1, context =>
        {
            editor = context;
            return new TextBox();
        });
        await fixture.LayoutAsync();
        var drawer = fixture.Drawer;
        Assert.Same(drawer, transition.Enter);

        editor!.Complete(42);
        Assert.Equal(new OverlayResult<int>.Completed(42), await shown.WaitAsync(TimeSpan.FromSeconds(3)));
        Assert.Same(fixture.Opener, fixture.Window.FocusManager!.GetFocusedElement());
        Assert.False(fixture.Host.HasModal);
        Assert.Same(drawer, transition.Exit);
        Assert.True(drawer.IsEffectivelyVisible);
        Assert.False(drawer.IsHitTestVisible);
        Assert.False(drawer.IsEffectivelyEnabled);

        if (replace)
        {
            var next = fixture.Session.BottomSheets.ShowAsync<int, int>(2, _ => new TextBox());
            await fixture.LayoutAsync();
            Assert.True(transition.ExitCancellation.IsCancellationRequested);
            transition.Done.TrySetResult();
            await fixture.LayoutAsync();
            Assert.False(next.IsCompleted);
            Assert.True(drawer.IsOpen);
            Assert.True(drawer.IsEffectivelyEnabled);
            Assert.True(drawer.IsHitTestVisible);
            Assert.Same(fixture.Host.BottomSheet, drawer.Drawer);
        }
        else
        {
            transition.Done.TrySetResult();
            await fixture.LayoutAsync();
            Assert.False(drawer.IsVisible);
            Assert.Null(drawer.Drawer);
        }
    }

    [AvaloniaFact]
    public async Task Swipe_OnlyExitsAfterApprovalAndCancelsOnDetach()
    {
        await using var fixture = new BottomSheetFixture();
        var transition = new Gate();
        fixture.Host.BottomSheetTransition = transition;
        fixture.Host.ShowBottomSheetHandle = true;
        var attempts = 0;
        var shown = fixture.Session.BottomSheets.ShowAsync<int, int>(1, context =>
        {
            context.Dismissal!.CanDismissAsync = _ => new(++attempts == 2);
            return new Border { Height = 150 };
        });
        await fixture.LayoutAsync();
        // Freeze the pane at its requested height before sending headless pointer input.
        var pane = fixture.Drawer.GetVisualDescendants().OfType<Panel>()
            .Single(panel => panel.Name == "PART_PaneRoot" && panel.TemplatedParent is SplitView);
        pane.Transitions = null;
        await fixture.LayoutAsync();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(3);
        var handle = fixture.Drawer.GetVisualDescendants().OfType<Thumb>()
            .Single(AppShellOverlayHost.GetIsBottomSheetResizeHandle);

        Swipe();
        await fixture.LayoutAsync();
        Assert.Equal(1, attempts);
        Assert.False(shown.IsCompleted);
        Assert.Null(transition.Exit);

        Swipe();
        await fixture.LayoutAsync();
        Assert.Equal(2, attempts);
        Assert.Equal(new OverlayResult<int>.Closed(OverlayDismissal.Dismissed),
            await shown.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Same(fixture.Drawer, transition.Exit);
        fixture.Window.Close();
        Assert.True(transition.ExitCancellation.IsCancellationRequested);

        void Swipe()
        {
            var start = handle.TranslatePoint(new Rect(handle.Bounds.Size).Center, fixture.Window)!.Value;
            using var pointer = fixture.Window.TouchBegin(start);
            var end = start + new Vector(0, 85);
            fixture.Window.TouchMove(pointer, end);
            fixture.Window.TouchEnd(pointer, end);
        }
    }

    private sealed class Gate : IPageTransition
    {
        internal Visual? Enter { get; private set; }
        internal Visual? Exit { get; private set; }
        internal CancellationToken ExitCancellation { get; private set; }
        internal TaskCompletionSource Done { get; } = new();

        public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
        {
            if (to is not null)
            {
                Enter = to;
                return Task.CompletedTask;
            }

            Exit = from;
            ExitCancellation = cancellationToken;
            return Done.Task.WaitAsync(cancellationToken);
        }
    }
}
