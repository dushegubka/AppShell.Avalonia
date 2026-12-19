namespace AppShell.Avalonia.Controls.Transitions;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Data;
using global::Avalonia.Media;
using global::Avalonia.Rendering.Composition;

/// <summary>One compositor run per visual. The resource describing a transition may be shared by many windows.</summary>
internal sealed class CompositionTransition
{
    private static readonly AttachedProperty<CompositionTransition?> _currentProperty =
        AvaloniaProperty.RegisterAttached<Visual, CompositionTransition?>("ActiveTransition",
            typeof(CompositionTransition));

    private readonly Visual _surface;
    private readonly CompositionVisual _visual;
    private readonly CompositionTrack _track;
    private readonly ITransform? _initialTransform;
    private CancellationTokenSource? _lifetime;
    private IDisposable? _opacity;
    private IDisposable? _x;
    private IDisposable? _y;
    private Task? _finished;
    private bool _detached;

    private CompositionTransition(Visual surface, CompositionVisual visual, CompositionTrack track)
    {
        _surface = surface;
        _visual = visual;
        _track = track;
        _initialTransform = surface.RenderTransform;
    }

    internal static Task PlayAsync(Visual target, Animation animation, CancellationToken token, bool isolated = false)
    {
        if (CompositionTrack.Read(animation) is { } track && TryGetVisual(target, track.Moves) is { } visual)
        {
            var hold = animation.FillMode is FillMode.Both or FillMode.Forward;
            // Let Avalonia install its standard transform group if the final translation must persist.
            if (hold && track.Moves && target.RenderTransform is null)
            {
                return animation.RunAsync(target, token);
            }

            return new CompositionTransition(target, visual, track).RunAsync(hold, isolated, token);
        }

        return animation.RunAsync(target, token);
    }

    internal static Task? TrySlide(Visual target, MotionFrame from, MotionFrame to, TimeSpan duration, Easing easing,
        CancellationToken token)
    {
        if (!CompositionTrack.Supports(easing, duration) || TryGetVisual(target, true) is not { } visual)
        {
            return null;
        }

        var track = new CompositionTrack(from, to, easing, duration);
        return new CompositionTransition(target, visual, track).RunAsync(true, true, token);
    }

    private static CompositionVisual? TryGetVisual(Visual target, bool moves)
    {
        if (moves && target.RenderTransform is not (null or TranslateTransform) ||
            ElementComposition.GetElementVisual(target) is not { IsDisposed: false } visual ||
            visual.ImplicitAnimations is not null || visual.Translation != default ||
            target.GetValue(_currentProperty) is not null)
        {
            return null;
        }

        return visual;
    }

    internal static MotionFrame? Interrupt(Visual surface)
    {
        if (surface.GetValue(_currentProperty) is not { } current)
        {
            return null;
        }

        // A busy UI may not have processed completion yet. The last compositor tick can skip easing(1).
        var frame = current._finished?.IsCompletedSuccessfully == true
            ? current._track.End
            : current._track.Sample(surface);
        current.Release();
        return frame;
    }

    private async Task RunAsync(bool hold, bool isolated, CancellationToken token)
    {
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(token);
        _lifetime = lifetime;
        _surface.DetachedFromVisualTree += OnDetached;
        _surface.SetValue(_currentProperty, this);
        try
        {
            if (!isolated)
            {
                HoldAnimatedProperties();
            }

            _track.Start(_visual, _surface);
            _finished = WaitForCompletionAsync(_visual.Compositor.RequestCommitAsync(), _track.Duration,
                lifetime.Token);
            try
            {
                await _finished;
            }
            catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
            {
                // Animation.RunAsync completes normally on cancellation. A detach fills to the end.
                if (hold && _surface.GetValue(_currentProperty) == this)
                {
                    var frame = _detached ? _track.End : _track.Sample(_surface);
                    frame.Apply(_surface, _initialTransform);
                }

                return;
            }

            if (hold && _surface.GetValue(_currentProperty) == this && !_visual.IsDisposed)
            {
                _track.End.Apply(_surface, _initialTransform);
            }
        }
        finally
        {
            Release();
        }
    }

    private void HoldAnimatedProperties()
    {
        // Keep UI bindings alive under the animation, without letting changes shift its origin mid-flight.
        if (_track.Fades)
        {
            _opacity = _surface.SetValue(Visual.OpacityProperty, _surface.Opacity, BindingPriority.Animation);
        }

        if (_initialTransform is not TranslateTransform position)
        {
            return;
        }

        if (_track.End.X.HasValue)
        {
            _x = position.SetValue(TranslateTransform.XProperty, position.X, BindingPriority.Animation);
        }

        if (_track.End.Y.HasValue)
        {
            _y = position.SetValue(TranslateTransform.YProperty, position.Y, BindingPriority.Animation);
        }
    }

    private static async Task WaitForCompletionAsync(Task committed, TimeSpan duration, CancellationToken token)
    {
        // Avalonia 12 has no completion event on explicit keyframes. Start the deadline only after
        // the render thread receives the batch. No UI timer or per-frame dispatch is required.
        await committed.WaitAsync(token).ConfigureAwait(false);
        await Task.Delay(duration, TimeProvider.System, token).ConfigureAwait(false);
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _detached = true;
        _lifetime?.Cancel();
    }

    private void Release()
    {
        if (_surface.GetValue(_currentProperty) != this)
        {
            return;
        }

        _surface.DetachedFromVisualTree -= OnDetached;
        _lifetime = null;
        _x?.Dispose();
        _y?.Dispose();
        _opacity?.Dispose();
        _surface.ClearValue(_currentProperty);
        if (_visual.IsDisposed)
        {
            return;
        }

        if (_track.Moves)
        {
            _visual.Translation = default;
        }

        if (_track.Fades)
        {
            RestoreOpacity(_visual, _surface);
        }
    }

    internal static void RestoreOpacity(CompositionVisual visual, Visual surface)
    {
        // Equal assignments are suppressed by the client even when the server is still animating.
        // Both writes enter the same batch, which sends only the restored value.
        var opacity = (float)surface.Opacity;
        if (visual.Opacity.Equals(opacity))
        {
            visual.Opacity = opacity == 0 ? 1 : 0;
        }

        visual.Opacity = opacity;
    }
}
