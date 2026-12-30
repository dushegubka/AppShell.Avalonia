namespace AppShell.Avalonia.Tests.Overlays.Toasts;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastMotionTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Timeout_ReleasesSlotBeforeDecorativeExit(bool positioned)
    {
        await using var fixture = new ToastTimingFixture(1);
        var transition = new Gate();
        var host = fixture.Host;
        host.Resources["AppShell.Motion.ToastTransition"] = transition;
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        fixture.Window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        host.Theme = (ControlTheme)fixture.Window.FindResource(typeof(AppShellOverlayHost))!;
        var duration = TimeSpan.FromSeconds(10);
        var shown = positioned
            ? fixture.Session.Toasts.ShowAtAsync(new Point(42, 70), "first", duration)
            : fixture.Session.Toasts.ShowAsync("first", duration);
        await Dispatcher.UIThread.InvokeAsync(fixture.Window.UpdateLayout, DispatcherPriority.Background);
        var view = Assert.IsAssignableFrom<Control>(transition.Enter);

        fixture.Clock.Timers.Single().InvokeCallback();
        Assert.Equal(OverlayDismissal.TimedOut, await shown.WaitAsync(TimeSpan.FromSeconds(3)));
        Assert.Empty(host.Toasts);
        Assert.Same(view, transition.Exit);
        Assert.True(view.IsEffectivelyVisible);
        Assert.False(view.IsHitTestVisible);
        Assert.False(view.IsEffectivelyEnabled);

        var next = fixture.Session.Toasts.ShowAsync("next", duration);
        await Dispatcher.UIThread.InvokeAsync(fixture.Window.UpdateLayout, DispatcherPriority.Background);
        Assert.True(transition.ExitToken.IsCancellationRequested);
        Assert.False(view.IsAttachedToVisualTree());
        Assert.Equal("next", Assert.Single(host.Toasts).Content);
        fixture.Window.Close();
        Assert.Equal(OverlayDismissal.HostClosed, await next.WaitAsync(TimeSpan.FromSeconds(3)));
    }

    private sealed class Gate : IPageTransition
    {
        internal Visual? Enter { get; private set; }
        internal Visual? Exit { get; private set; }
        internal CancellationToken ExitToken { get; private set; }

        public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
        {
            if (to is not null)
            {
                Enter = to;
                return Task.CompletedTask;
            }

            Exit = from;
            ExitToken = cancellationToken;
            return Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }
}
