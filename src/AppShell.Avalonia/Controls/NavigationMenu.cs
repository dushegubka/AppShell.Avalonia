namespace AppShell.Avalonia.Controls;

/// <summary>Built-in AppShell section menus. Use NavigationLayout.Placement to choose an edge.</summary>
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
    Drawer,

    /// <summary>A floating strip over the page. It does not reserve page space.</summary>
    Dock,

    /// <summary>A compact strip of equal-width segments.</summary>
    Segmented,

    /// <summary>AppShell section tree with independently expandable groups.</summary>
    Tree,

    /// <summary>Numbered section choices. The application owns workflow validation.</summary>
    Stepper,

    /// <summary>Wrapping tiles. A horizontal grid without an explicit height scrolls within half the shell height.</summary>
    Grid,

    /// <summary>Searches all sections, including those in nested groups, in a dismissible tile launcher.</summary>
    Launcher,

    /// <summary>A bar of root destinations. Each group opens its children in columns.</summary>
    MegaMenu,

    /// <summary>A tree with one expanded branch per level.</summary>
    Accordion,

    /// <summary>Root destinations alongside the current branch.</summary>
    DualRail,

    /// <summary>A circular flyout. When the targets cannot fit without overlapping, it uses columns.</summary>
    Radial
}
