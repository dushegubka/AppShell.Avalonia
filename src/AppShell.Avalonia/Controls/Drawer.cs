namespace AppShell.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Collections;
using global::Avalonia.Controls;
using Drawers;

/// <summary>Presentation and adaptive layout options for a native DrawerPage.</summary>
public static class Drawer
{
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
