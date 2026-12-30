namespace AppShell.Avalonia.Themes;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Input;
using global::Avalonia.Layout;
using global::Avalonia.Logging;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Transitions;

/// <summary>Runs transitions on the template's isolated decorator, never on the application's drawer content.</summary>
internal sealed class DrawerTransitionHost
{
    private const string DurationKey = "AppShell.TopDrawerSlideDuration";
    private const string CancellationFailure = "Drawer transition cancellation failed: {Error}";
    private const string TransitionFailure = "Drawer transition failed: {Error}";

    public static readonly AttachedProperty<bool> TrackProperty =
        AvaloniaProperty.RegisterAttached<Decorator, bool>("Track", typeof(DrawerTransitionHost));

    private readonly Decorator _surface;
    private readonly Panel _pane;
    private readonly SplitView _split;
    private readonly DrawerPage _drawer;
    private CancellationTokenSource? _active;
    private TranslateTransform? _position;
    private IDisposable? _defaultTransform;
    private IDisposable? _heightAnimation;
    private IDisposable? _visibility;
    private IDisposable? _size;
    private IDisposable? _input;

    static DrawerTransitionHost()
    {
        TrackProperty.Changed.AddClassHandler<Decorator>(static (surface, _) =>
        {
            if (GetTrack(surface))
            {
                surface.AttachedToVisualTree += OnAttached;
            }
            else
            {
                surface.AttachedToVisualTree -= OnAttached;
            }
        });
    }

    private DrawerTransitionHost(Decorator surface, Panel pane, SplitView split, DrawerPage drawer)
    {
        _surface = surface;
        _pane = pane;
        _split = split;
        _drawer = drawer;
        surface.DetachedFromVisualTree += OnDetached;
        drawer.PropertyChanged += OnDrawerChanged;
        pane.ResourcesChanged += OnResourcesChanged;
        UpdateHeightAnimation();
        if (drawer.IsOpen)
        {
            ChangeDirection();
        }
    }

    public static bool GetTrack(Decorator surface) => surface.GetValue(TrackProperty);
    public static void SetTrack(Decorator surface, bool value) => surface.SetValue(TrackProperty, value);

    private static void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Decorator
                {
                    TemplatedParent: SplitView
                    {
                        TemplatedParent: DrawerPage { Name: not "PART_BottomSheetDrawer" } drawer
                    } split
                }
                surface && surface.GetVisualParent() is Panel pane)
        {
            _ = new DrawerTransitionHost(surface, pane, split, drawer);
        }
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _surface.DetachedFromVisualTree -= OnDetached;
        _drawer.PropertyChanged -= OnDrawerChanged;
        _pane.ResourcesChanged -= OnResourcesChanged;
        Stop();
        _heightAnimation?.Dispose();
    }

    private void OnDrawerChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == DrawerPage.IsOpenProperty)
        {
            ChangeDirection();
        }
        else if (e.Property == Drawer.TransitionProperty)
        {
            UpdateHeightAnimation();
        }
        else if (e.Property == DrawerPage.DrawerPlacementProperty || e.Property == DrawerPage.DisplayModeProperty ||
                 e.Property == Visual.IsVisibleProperty && !_drawer.IsVisible)
        {
            Stop();
            UpdateHeightAnimation();
        }
    }

    private IPageTransition? Transition => Drawer.GetTransition(_drawer) ??
                                           _pane.FindResource("AppShell.Motion.DrawerTransition") as IPageTransition;

    private void OnResourcesChanged(object? sender, ResourcesChangedEventArgs e)
    {
        if (DrawerMotion.Duration(_pane) <= TimeSpan.Zero)
        {
            Stop();
        }

        UpdateHeightAnimation();
    }

    private void UpdateHeightAnimation()
    {
        if (!IsCompact && Transition is not null)
        {
            _heightAnimation ??= _pane.SetValue(Animatable.TransitionsProperty, null, BindingPriority.Animation);
        }
        else
        {
            _heightAnimation?.Dispose();
            _heightAnimation = null;
        }
    }

    private bool IsCompact => _drawer.DisplayMode is
        SplitViewDisplayMode.CompactInline or SplitViewDisplayMode.CompactOverlay;

    private bool IsVertical => _drawer.DrawerPlacement is DrawerPlacement.Top or DrawerPlacement.Bottom;

    private void ChangeDirection()
    {
        _surface.LayoutUpdated -= OnLaidOut;
        if (!_drawer.IsVisible || IsCompact || DrawerMotion.Duration(_pane) <= TimeSpan.Zero || (Transition is null &&
                _drawer.DrawerPlacement != DrawerPlacement.Top))
        {
            Stop();
            return;
        }

        if (_drawer.IsOpen)
        {
            ReleaseExit();
            // The closed local SplitView still occupies its cross axis. Measure the newly expanded pane first.
            if (!_pane.IsArrangeValid || !_surface.IsArrangeValid || !HasExtent())
            {
                _surface.LayoutUpdated += OnLaidOut;
                return;
            }
        }

        BeginTransition();
    }

    private bool HasExtent() => (IsVertical ? _surface.Bounds.Height : _surface.Bounds.Width) > 0;

    private void OnLaidOut(object? sender, EventArgs e)
    {
        _surface.LayoutUpdated -= OnLaidOut;
        if (_drawer.IsOpen)
        {
            BeginTransition();
        }
    }

    private void BeginTransition()
    {
        var duration = DrawerMotion.Duration(_pane, DurationKey);
        if (!HasExtent() || duration <= TimeSpan.Zero)
        {
            Stop();
            return;
        }

        // Resolve both the transition and its target after the initial adaptive layout has settled.
        var transition = Transition;
        // Once a custom effect is in flight, finish its reversal on the same decorator,
        // even if the width just crossed back to the default top slide.
        var usePane = transition is null && (_active is null || _defaultTransform is not null);
        if (transition is null)
        {
            if (_drawer.DrawerPlacement != DrawerPlacement.Top ||
                (_pane.IsSet(Visual.RenderTransformProperty) &&
                 (_position is null || !ReferenceEquals(_pane.RenderTransform, _position))))
            {
                Stop();
                return;
            }

            var slide = new DrawerSlide { Duration = duration };
            if (_pane.FindResource("AppShell.Motion.Easing") is Easing easing)
            {
                slide.Easing = easing;
            }

            transition = slide;
        }

        if (!_drawer.IsOpen)
        {
            // Back and IsOpen change synchronously. Keep only the exiting visual, outside hit testing.
            _visibility = _split.SetValue(Visual.IsVisibleProperty, true, BindingPriority.Animation);
            _input = _pane.SetValue(InputElement.IsHitTestVisibleProperty, false, BindingPriority.Animation);
            _size = _pane.SetValue(IsVertical ? Layoutable.HeightProperty : Layoutable.WidthProperty,
                IsVertical ? _pane.Bounds.Height : _pane.Bounds.Width, BindingPriority.Animation);
        }

        _ = PlayAsync(transition, _drawer.IsOpen, usePane);
    }

    private async Task PlayAsync(IPageTransition transition, bool opening, bool usePane)
    {
        var previous = _active;
        using var run = new CancellationTokenSource();
        _active = run;
        try
        {
            var surface = PrepareSurface(previous, opening, usePane);
            var task = transition is KeyFrameTransition frames
                ? DrawerMotion.StartAsync(frames, surface, opening, previous is not null, run.Token)
                : transition.Start(opening ? null : surface, opening ? surface : null, opening, run.Token);
            await task.WaitAsync(run.Token);
        }
        catch (OperationCanceledException) when (run.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            Cancel(run);
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, TransitionFailure, error);
        }
        finally
        {
            if (_active == run)
            {
                _active = null;
                ResetSurface();
            }
        }
    }

    private Control PrepareSurface(CancellationTokenSource? previous, bool opening, bool usePane)
    {
        var source = _defaultTransform is null ? (Control)_surface : _pane;
        var translation = source.RenderTransform as TranslateTransform;
        var frame = previous is null ? null : CompositionTransition.Interrupt(source);
        var x = frame?.X ?? translation?.X ?? 0;
        var y = frame?.Y ?? translation?.Y ?? 0;
        var opacity = frame?.Opacity ?? source.Opacity;
        Cancel(previous);
        if (previous is not null)
        {
            ClearMotion();
        }

        if (usePane)
        {
            _position = new TranslateTransform(0, previous is null && opening ? -_pane.Bounds.Height : y);
            _defaultTransform = _pane.SetValue(Visual.RenderTransformProperty, _position, BindingPriority.Style);
            return _pane;
        }

        if (previous is not null)
        {
            _surface.RenderTransform = new TranslateTransform(x, y);
            _surface.Opacity = opacity;
        }

        return _surface;
    }

    private void Cancel(CancellationTokenSource? run)
    {
        try
        {
            run?.Cancel();
        }
        catch (AggregateException error)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, CancellationFailure, error);
        }
    }

    private void Stop()
    {
        _surface.LayoutUpdated -= OnLaidOut;
        if (_active is not null)
        {
            CompositionTransition.Interrupt(_defaultTransform is null ? _surface : _pane);
        }

        Cancel(_active);
        if (_active is not null)
        {
            _active = null;
            ResetSurface();
        }
    }

    private void ResetSurface()
    {
        ReleaseExit();
        ClearMotion();
    }

    private void ClearMotion()
    {
        _defaultTransform?.Dispose();
        _defaultTransform = null;
        _position = null;
        _surface.ClearValue(Visual.RenderTransformProperty);
        _surface.ClearValue(Visual.OpacityProperty);
        _surface.ClearValue(Visual.IsVisibleProperty);
    }

    private void ReleaseExit()
    {
        _size?.Dispose();
        _visibility?.Dispose();
        _input?.Dispose();
        _size = _visibility = _input = null;
    }
}
