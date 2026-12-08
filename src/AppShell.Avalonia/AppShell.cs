namespace AppShell.Avalonia;

using global::Avalonia;
using global::Avalonia.Controls;

/// <summary>Hosts top-level pages and adapts tab placement to the width of the shell.</summary>
public sealed class AppShell : TabbedPage
{
    public static readonly StyledProperty<bool> IsAdaptiveProperty =
        AvaloniaProperty.Register<AppShell, bool>(nameof(IsAdaptive), true);

    public static readonly StyledProperty<double> WideLayoutMinWidthProperty =
        AvaloniaProperty.Register<AppShell, double>(nameof(WideLayoutMinWidth), 800,
            validate: width => double.IsFinite(width) && width > 0);

    static AppShell()
    {
        TabPlacementProperty.OverrideMetadata<AppShell>(new StyledPropertyMetadata<TabPlacement>(
            coerce: static (control, placement) => ((AppShell)control).ResolvePlacement(placement)));
    }

    public bool IsAdaptive
    {
        get => GetValue(IsAdaptiveProperty);
        set => SetValue(IsAdaptiveProperty, value);
    }

    public double WideLayoutMinWidth
    {
        get => GetValue(WideLayoutMinWidthProperty);
        set => SetValue(WideLayoutMinWidthProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(TabbedPage);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == BoundsProperty || change.Property == IsAdaptiveProperty ||
            change.Property == WideLayoutMinWidthProperty)
        {
            CoerceValue(TabPlacementProperty);
        }
    }

    private TabPlacement ResolvePlacement(TabPlacement placement)
    {
        if (!IsAdaptive)
        {
            return placement;
        }

        return Bounds.Width >= WideLayoutMinWidth ? TabPlacement.Left : TabPlacement.Bottom;
    }
}
