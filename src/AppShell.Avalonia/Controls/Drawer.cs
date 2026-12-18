namespace AppShell.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Collections;
using global::Avalonia.Controls;
using Drawers;

/// <summary>Optional adaptive settings for a native DrawerPage.</summary>
public static class Drawer
{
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
