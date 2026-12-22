namespace AppShell.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Collections;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using Drawers;

/// <summary>Presentation and adaptive layout options for a native DrawerPage.</summary>
public static class Drawer
{
    /// <summary>Maximum width of the moving top or bottom pane in DIP. Positive infinity removes the limit.</summary>
    public static readonly AttachedProperty<double> MaxWidthProperty =
        AvaloniaProperty.RegisterAttached<DrawerPage, double>("MaxWidth", typeof(Drawer),
            defaultValue: double.PositiveInfinity, validate: static value => value >= 0);

    /// <inheritdoc cref="MaxWidthProperty"/>
    public static double GetMaxWidth(DrawerPage drawer) => drawer.GetValue(MaxWidthProperty);

    /// <inheritdoc cref="MaxWidthProperty"/>
    public static void SetMaxWidth(DrawerPage drawer, double value) =>
        drawer.SetValue(MaxWidthProperty, value);

    /// <summary>Positions the top or bottom pane within the drawer host.</summary>
    public static readonly AttachedProperty<HorizontalAlignment> HorizontalAlignmentProperty =
        AvaloniaProperty.RegisterAttached<DrawerPage, HorizontalAlignment>("HorizontalAlignment", typeof(Drawer),
            defaultValue: HorizontalAlignment.Stretch);

    /// <inheritdoc cref="HorizontalAlignmentProperty"/>
    public static HorizontalAlignment GetHorizontalAlignment(DrawerPage drawer) =>
        drawer.GetValue(HorizontalAlignmentProperty);

    /// <inheritdoc cref="HorizontalAlignmentProperty"/>
    public static void SetHorizontalAlignment(DrawerPage drawer, HorizontalAlignment value) =>
        drawer.SetValue(HorizontalAlignmentProperty, value);

    /// <summary>Maximum height of the moving left or right pane in DIP. Positive infinity removes the limit.</summary>
    public static readonly AttachedProperty<double> MaxHeightProperty =
        AvaloniaProperty.RegisterAttached<DrawerPage, double>("MaxHeight", typeof(Drawer),
            defaultValue: double.PositiveInfinity, validate: static value => value >= 0);

    /// <inheritdoc cref="MaxHeightProperty"/>
    public static double GetMaxHeight(DrawerPage drawer) => drawer.GetValue(MaxHeightProperty);

    /// <inheritdoc cref="MaxHeightProperty"/>
    public static void SetMaxHeight(DrawerPage drawer, double value) =>
        drawer.SetValue(MaxHeightProperty, value);

    /// <summary>Positions the left or right pane within the drawer host.</summary>
    public static readonly AttachedProperty<VerticalAlignment> VerticalAlignmentProperty =
        AvaloniaProperty.RegisterAttached<DrawerPage, VerticalAlignment>("VerticalAlignment", typeof(Drawer),
            defaultValue: VerticalAlignment.Stretch);

    /// <inheritdoc cref="VerticalAlignmentProperty"/>
    public static VerticalAlignment GetVerticalAlignment(DrawerPage drawer) =>
        drawer.GetValue(VerticalAlignmentProperty);

    /// <inheritdoc cref="VerticalAlignmentProperty"/>
    public static void SetVerticalAlignment(DrawerPage drawer, VerticalAlignment value) =>
        drawer.SetValue(VerticalAlignmentProperty, value);

    /// <summary>Controls the built-in resize indicator. Defaults to <see cref="DrawerResizeIndicator.Auto"/>.</summary>
    /// <remarks>Only the marker changes. Enable resizing with <see cref="DrawerLayout.IsResizable"/>.
    /// An explicit <see cref="DrawerLayout.ResizeIndicator"/> takes precedence while that layout is active.</remarks>
    public static readonly AttachedProperty<DrawerResizeIndicator> ResizeIndicatorProperty =
        AvaloniaProperty.RegisterAttached<DrawerPage, DrawerResizeIndicator>("ResizeIndicator", typeof(Drawer),
            defaultValue: DrawerResizeIndicator.Auto, validate: static value => Enum.IsDefined(value));

    /// <summary>Gets the effective indicator mode, including any active layout override.</summary>
    public static DrawerResizeIndicator GetResizeIndicator(DrawerPage drawer) =>
        drawer.GetValue(ResizeIndicatorProperty);

    /// <summary>Sets the drawer's preferred resize indicator mode.</summary>
    public static void SetResizeIndicator(DrawerPage drawer, DrawerResizeIndicator value) =>
        drawer.SetValue(ResizeIndicatorProperty, value);

    /// <summary>Overrides the drawer theme's entrance and exit on the moving surface.</summary>
    public static readonly AttachedProperty<IPageTransition?> TransitionProperty =
        AvaloniaProperty.RegisterAttached<DrawerPage, IPageTransition?>("Transition", typeof(Drawer));

    /// <summary>Gets the transition selected by the current layout, or the drawer's own value.</summary>
    public static IPageTransition? GetTransition(DrawerPage drawer) => drawer.GetValue(TransitionProperty);

    /// <summary>Sets the transition used by the drawer template. Null restores the theme behavior.</summary>
    /// <remarks>Opening passes (null, surface, true), closing passes (surface, null, false).
    /// The surface is the isolated decorator in the AppShell SplitView template, not the drawer's content.
    /// On reversal the host cancels the previous run and seeds the current translation and opacity.
    /// Custom transitions must honor cancellation and consume that starting state for a seamless reversal.
    /// A completely replaced SplitView template owns its own motion. Compact modes keep the visible strip in place.</remarks>
    public static void SetTransition(DrawerPage drawer, IPageTransition? value) =>
        drawer.SetValue(TransitionProperty, value);

    /// <summary>Controls how far a hosted drawer's non-null backdrop extends. Defaults to the content area.</summary>
    public static readonly AttachedProperty<DrawerBackdropScope> BackdropScopeProperty =
        AvaloniaProperty.RegisterAttached<DrawerPage, DrawerBackdropScope>("BackdropScope", typeof(Drawer),
            defaultValue: DrawerBackdropScope.Content);

    /// <summary>Gets the effective scope, including the active layout override.</summary>
    public static DrawerBackdropScope GetBackdropScope(DrawerPage drawer) => drawer.GetValue(BackdropScopeProperty);

    /// <summary>Sets the backdrop area for a drawer in <see cref="AppShell.Drawers"/>.</summary>
    /// <remarks>A null <see cref="DrawerPage.BackdropBrush"/> leaves the shell unshaded.
    /// The scope never extends outside the owning shell or changes the drawer's layout behavior.</remarks>
    public static void SetBackdropScope(DrawerPage drawer, DrawerBackdropScope value) =>
        drawer.SetValue(BackdropScopeProperty, value);

    private static readonly AttachedProperty<DrawerLayoutController?> _rulesProperty =
        AvaloniaProperty.RegisterAttached<DrawerPage, DrawerLayoutController?>("LayoutController", typeof(Drawer));

    /// <summary>The last rule with the highest matching minimum width wins.
    /// Rules disable the native breakpoint and leave IsOpen under application control.</summary>
    public static AvaloniaList<DrawerLayout> GetLayouts(DrawerPage drawer)
    {
        if (drawer.GetValue(_rulesProperty) is { } rules)
        {
            return rules.Rules;
        }

        rules = new DrawerLayoutController(drawer);
        drawer.SetValue(_rulesProperty, rules);
        return rules.Rules;
    }
}
