namespace AppShell.Avalonia.Controls;

/// <summary>How the built-in horizontal menu shares the available width between visible entries.</summary>
public enum NavigationDistribution
{
    /// <summary>Use the menu's default layout, preserving its natural widths.</summary>
    Auto,

    /// <summary>Pack entries at the start with just the configured spacing.</summary>
    Compact,

    /// <summary>Give every entry, including the overflow button, an equal slot.</summary>
    Equal,

    /// <summary>Divide extra space between entries, keeping the outer edges flush.</summary>
    SpaceBetween,

    /// <summary>Give each entry matching leading and trailing space in addition to the minimum gap.</summary>
    SpaceAround
}
