namespace AppShell.Avalonia.Controls;

/// <summary>Built-in section menu presentations. The side and floating surface are independent.</summary>
public enum NavigationMenu
{
    /// <summary>Navigation buttons with icons above labels.</summary>
    Bar,

    /// <summary>Compact navigation with a highlighted icon.</summary>
    Rail,

    /// <summary>Expanded navigation rows with leading icons.</summary>
    Sidebar,

    /// <summary>Tab headers with an active indicator.</summary>
    Tabs,

    /// <summary>Collapsible section list in a native drawer.</summary>
    Drawer
}
