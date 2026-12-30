namespace AppShell.Avalonia.Overlays.Hosting;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Logging;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Dismissal;

internal sealed class OverlayMotion
{
    private readonly AppShellOverlayHost _host;
    private readonly Dictionary<OverlayPresentation, Surface> _surfaces = [];
    private ContentPresenter? _dialogPresenter;
    private OverlayPresentation? _outgoingDialog;

    internal OverlayMotion(AppShellOverlayHost host)
    {
        _host = host;
        host.ResourcesChanged += OnResourcesChanged;
    }

    private bool Enabled => _host.FindResource("AppShell.Motion.Enabled") is not false &&
                            (_host.FindResource("AppShell.Motion.Duration") is not TimeSpan duration ||
                             duration > TimeSpan.Zero);

    private void OnResourcesChanged(object? sender, ResourcesChangedEventArgs args)
    {
        if (_surfaces.Count != 0 && !Enabled)
        {
            Interrupt();
        }
    }

    internal void ConnectDialog(ContentPresenter? presenter)
    {
        _dialogPresenter = presenter;
        if (_host.Dialog is { } current)
        {
            ChangeDialog(null, current);
        }
    }

    internal void ChangeDialog(OverlayPresentation? previous, OverlayPresentation? current)
    {
        if (_outgoingDialog is { } outgoing)
        {
            Stop(outgoing);
        }

        if (_dialogPresenter is not { } presenter)
        {
            return;
        }

        if (previous is not null)
        {
            if (previous.IsClosed && current is null && _host.Modals.Current is null &&
                ReferenceEquals(presenter.Content, previous) && _surfaces.ContainsKey(previous))
            {
                // Keep the existing template mounted while logical state and focus return to the page.
                var content = presenter.SetValue(ContentPresenter.ContentProperty, previous, BindingPriority.Animation);
                // A custom template can place the presenter next to the page. Only take over
                // a dedicated backdrop, never the input state of a shared layout panel.
                var backdrop = presenter.Parent is Control parent && Modal.GetIsBackdrop(parent) ? parent : null;
                var visible = backdrop?.SetValue(Visual.IsVisibleProperty, true, BindingPriority.Animation);
                var input = backdrop?.SetValue(InputElement.IsHitTestVisibleProperty, false, BindingPriority.Animation);
                _outgoingDialog = previous;
                if (Exit(previous, Clear))
                {
                    return;
                }

                Clear();

                void Clear()
                {
                    _outgoingDialog = null;
                    visible?.Dispose();
                    content?.Dispose();
                    input?.Dispose();
                }
            }
            else
            {
                Stop(previous);
            }
        }

        if (current is not null)
        {
            Enter(current, presenter, AppShellOverlayHost.DialogTransitionProperty);
        }
    }

    internal void Enter(OverlayPresentation presentation, Control visual, StyledProperty<IPageTransition?> property)
    {
        Stop(presentation);
        if (presentation.IsClosed)
        {
            return;
        }

        var surface = new Surface(visual, property);
        _surfaces.Add(presentation, surface);
        visual.DetachedFromVisualTree += OnDetached;
        Dispatcher.UIThread.Post(() =>
        {
            if (_surfaces.GetValueOrDefault(presentation) == surface)
            {
                if (visual.IsAttachedToVisualTree() && visual.IsEffectivelyVisible)
                {
                    surface.Started = true;
                    if (Enabled && _host.GetValue(property) is { } transition)
                    {
                        _ = PlayAsync(presentation, surface, transition);
                    }
                }
                else
                {
                    Stop(presentation);
                }
            }
        }, DispatcherPriority.Loaded);
    }

    // True transfers ownership of cleanup to the animation, even if it completes synchronously.
    internal bool Exit(OverlayPresentation presentation, Action cleanup)
    {
        if (!_surfaces.Remove(presentation, out var surface))
        {
            return false;
        }

        var visual = surface.Visual;
        Cancel(surface);
        if (!surface.Started || !visual.IsAttachedToVisualTree() || !visual.IsEffectivelyVisible ||
            !ReferenceEquals(_host.Services?.Host, _host) || !Enabled ||
            _host.GetValue(surface.Property) is not { } transition)
        {
            return false;
        }

        var exit = new Surface(visual, surface.Property) { Cleanup = cleanup };
        _surfaces.Add(presentation, exit);
        visual.DetachedFromVisualTree += OnDetached;
        exit.HitTest = visual.SetValue(InputElement.IsHitTestVisibleProperty, false, BindingPriority.Animation);
        exit.Input = visual.SetValue(InputElement.IsEnabledProperty, false, BindingPriority.Animation);
        _ = PlayAsync(presentation, exit, transition);
        return true;
    }

    private async Task PlayAsync(OverlayPresentation presentation, Surface surface, IPageTransition transition)
    {
        var entering = surface.Cleanup is null;
        using var cancellation = new CancellationTokenSource();
        surface.Cancellation = cancellation;
        var token = cancellation.Token;
        try
        {
            await transition.Start(entering ? null : surface.Visual, entering ? surface.Visual : null,
                entering, token).WaitAsync(token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(_host,
                "Overlay transition failed: {Error}", exception);
        }
        finally
        {
            surface.Cancellation = null;
            if (!entering && _surfaces.GetValueOrDefault(presentation) == surface)
            {
                Stop(presentation);
            }
        }
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        foreach (var pair in _surfaces)
        {
            if (ReferenceEquals(pair.Value.Visual, sender))
            {
                Stop(pair.Key);
                return;
            }
        }
    }

    internal void Stop(OverlayPresentation presentation)
    {
        if (_surfaces.Remove(presentation, out var surface))
        {
            Cancel(surface);
        }
    }

    private void Cancel(Surface surface)
    {
        surface.Visual.DetachedFromVisualTree -= OnDetached;
        CancelPlayback(surface);
        // Page transitions may hide their outgoing visual. This presenter can host the next dialog.
        if (surface.Cleanup is not null && !surface.Visual.IsVisible)
        {
            surface.Visual.SetCurrentValue(Visual.IsVisibleProperty, true);
        }

        surface.Input?.Dispose();
        surface.HitTest?.Dispose();
        surface.Cleanup?.Invoke();
    }

    private void CancelPlayback(Surface surface)
    {
        try
        {
            surface.Cancellation?.Cancel();
        }
        catch (AggregateException exception)
        {
            Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(_host,
                "Overlay transition cancellation failed: {Error}", exception);
        }
    }

    internal void Interrupt(AvaloniaProperty? property = null)
    {
        foreach (var pair in _surfaces.ToArray())
        {
            var surface = pair.Value;
            if (property is not null && surface.Property != property)
            {
                continue;
            }

            if (surface.Cleanup is not null)
            {
                Stop(pair.Key);
            }
            else
            {
                CancelPlayback(surface);
            }
        }
    }

    internal void StopAll()
    {
        foreach (var presentation in _surfaces.Keys.ToArray())
        {
            Stop(presentation);
        }
    }

    private sealed class Surface(Control visual, StyledProperty<IPageTransition?> property)
    {
        internal Control Visual { get; } = visual;
        internal StyledProperty<IPageTransition?> Property { get; } = property;
        internal CancellationTokenSource? Cancellation { get; set; }
        internal bool Started { get; set; }
        internal Action? Cleanup { get; init; }
        internal IDisposable? Input { get; set; }
        internal IDisposable? HitTest { get; set; }
    }
}
