namespace AppShell.Avalonia.Controls;

using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::Avalonia.Layout;

/// <summary>Overrides native drawer settings for a range of available widths, in DIP.
/// Omitted settings fall back to the drawer itself, independently of other rules.</summary>
public sealed class DrawerLayout
{
    /// <summary>Inclusive lower bound. Omit for a rule starting at zero.</summary>
    public double MinWidth
    {
        get;
        init => field = Validate(value, nameof(MinWidth));
    }

    /// <summary>The edge hosting the drawer in this range.</summary>
    public DrawerPlacement? Placement { get; init; }

    /// <summary>Whether to reserve space for the panel or place it over the content.</summary>
    public DrawerLayoutBehavior? LayoutBehavior { get; init; }

    /// <summary>Optional override for <see cref="Drawer.BackdropScopeProperty"/> in this width range.</summary>
    public DrawerBackdropScope? BackdropScope { get; init; }

    /// <summary>Override for both directions in this width range. Null keeps the drawer's transition.</summary>
    public IPageTransition? Transition { get; init; }

    /// <summary>Drawer width at the sides or height at the top and bottom.</summary>
    public double? Length
    {
        get;
        init => field = value is { } length ? Validate(length, nameof(Length)) : null;
    }

    /// <summary>Maximum width of the moving top or bottom pane in DIP. Positive infinity removes the limit.</summary>
    public double? MaxWidth
    {
        get;
        init => field = value is null or double.PositiveInfinity ? value : Validate(value.Value, nameof(MaxWidth));
    }

    /// <summary>Positions the top or bottom pane within the drawer host.</summary>
    public HorizontalAlignment? HorizontalAlignment { get; init; }

    /// <summary>Maximum height of the moving left or right pane in DIP. Positive infinity removes the limit.</summary>
    public double? MaxHeight
    {
        get;
        init => field = value is null or double.PositiveInfinity ? value : Validate(value.Value, nameof(MaxHeight));
    }

    /// <summary>Positions the left or right pane within the drawer host.</summary>
    public VerticalAlignment? VerticalAlignment { get; init; }

    /// <summary>Use a detached surface with rounded corners in the built-in theme.</summary>
    public bool IsFloating { get; init; }

    /// <summary>Override the indicator for this width range. Null keeps the drawer's current setting,
    /// including its binding. An explicit Auto uses the automatic behavior for this range.</summary>
    public DrawerResizeIndicator? ResizeIndicator
    {
        get;
        init => field = value is null || Enum.IsDefined(value.Value)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(ResizeIndicator));
    }

    /// <summary>Enable resizing by dragging the inner edge or using the arrow keys.</summary>
    public bool IsResizable { get; init; }

    private static double Validate(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0)
        {
            throw new ArgumentOutOfRangeException(name, value, null);
        }

        return value;
    }
}
