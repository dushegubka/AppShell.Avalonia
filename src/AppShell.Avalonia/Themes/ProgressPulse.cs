namespace AppShell.Avalonia.Themes;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Interactivity;
using global::Avalonia.Rendering.Composition;
using global::Avalonia.Rendering.Composition.Animations;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls.Transitions;

/// <summary>Runs only on the built-in indeterminate indicator, never on a custom progress template.</summary>
internal sealed class ProgressPulse
{
    public static readonly AttachedProperty<bool> ActiveProperty =
        AvaloniaProperty.RegisterAttached<Border, bool>("Active", typeof(ProgressPulse));

    private readonly Border _indicator;
    private Visual[] _ancestors = [];
    private IDisposable? _opacity;

    static ProgressPulse()
    {
        ActiveProperty.Changed.AddClassHandler<Border>(static (indicator, change) =>
        {
            if (change.NewValue is true)
            {
                _ = new ProgressPulse(indicator);
            }
        });
    }

    private ProgressPulse(Border indicator)
    {
        _indicator = indicator;
        indicator.Loaded += OnLoaded;
        indicator.DetachedFromVisualTree += OnDetached;
        indicator.PropertyChanged += OnChanged;
        if (indicator.IsLoaded)
        {
            Attach();
        }
    }

    public static bool GetActive(Border indicator) => indicator.GetValue(ActiveProperty);
    public static void SetActive(Border indicator, bool value) => indicator.SetValue(ActiveProperty, value);

    private void OnLoaded(object? sender, RoutedEventArgs args) => Attach();
    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs args) => Detach();

    private void Attach()
    {
        // Watch only the visible path of an indeterminate bar. No per-frame layout listener.
        _ancestors = _indicator.GetVisualAncestors().ToArray();
        foreach (var ancestor in _ancestors)
        {
            ancestor.PropertyChanged += OnChanged;
        }

        Refresh();
    }

    private void Detach()
    {
        Stop();
        foreach (var ancestor in _ancestors)
        {
            ancestor.PropertyChanged -= OnChanged;
        }

        _ancestors = [];
    }

    private void OnChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == ActiveProperty && ReferenceEquals(sender, _indicator) && !GetActive(_indicator))
        {
            _indicator.Loaded -= OnLoaded;
            _indicator.DetachedFromVisualTree -= OnDetached;
            _indicator.PropertyChanged -= OnChanged;
            Detach();
        }
        else if (change.Property == Visual.IsVisibleProperty && _indicator.IsLoaded)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        if (!_indicator.IsEffectivelyVisible)
        {
            Stop();
            return;
        }

        if (_opacity is not null || ElementComposition.GetElementVisual(_indicator) is not { IsDisposed: false } visual)
        {
            return;
        }

        _opacity = _indicator.SetValue(Visual.OpacityProperty, 0.3, BindingPriority.Animation);
        var pulse = visual.Compositor.CreateScalarKeyFrameAnimation();
        pulse.IterationBehavior = AnimationIterationBehavior.Forever;
        pulse.Direction = PlaybackDirection.Alternate;
        pulse.Duration = TimeSpan.FromSeconds(1);
        pulse.InsertKeyFrame(0, 0.3f);
        pulse.InsertKeyFrame(1, 1f);
        visual.Opacity = (float)_indicator.Opacity;
        visual.StartAnimation(nameof(CompositionVisual.Opacity), pulse);
    }

    private void Stop()
    {
        if (_opacity is null)
        {
            return;
        }

        _opacity.Dispose();
        _opacity = null;
        if (ElementComposition.GetElementVisual(_indicator) is { IsDisposed: false } visual)
        {
            CompositionTransition.RestoreOpacity(visual, _indicator);
        }
    }
}
