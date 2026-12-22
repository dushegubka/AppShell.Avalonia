namespace AppShell.Avalonia.Themes;

using global::Avalonia;
using global::Avalonia.Controls.Presenters;

/// <summary>Limits the native presenter's offset to the axes enabled by ScrollViewer.</summary>
internal sealed class AxisScrollPresenter : ScrollContentPresenter
{
    static AxisScrollPresenter()
    {
        // Avalonia 12.2 forwards both components of a diagonal gesture even when only
        // one axis is enabled. Keep the framework's range and NaN checks intact.
        var constrain = OffsetProperty.GetMetadata(typeof(ScrollContentPresenter)).CoerceValue!;
        OffsetProperty.OverrideMetadata<AxisScrollPresenter>(new(coerce: (source, offset) =>
        {
            var presenter = (AxisScrollPresenter)source;
            return constrain(source, new Vector(presenter.CanHorizontallyScroll ? offset.X : 0,
                presenter.CanVerticallyScroll ? offset.Y : 0));
        }));
    }

    protected override Type StyleKeyOverride => typeof(ScrollContentPresenter);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == CanHorizontallyScrollProperty || change.Property == CanVerticallyScrollProperty)
        {
            CoerceValue(OffsetProperty);
        }
    }
}
