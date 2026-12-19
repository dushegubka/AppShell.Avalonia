namespace AppShell.Avalonia.Controls;

/// <summary>Presentation of nested section groups within one width range.</summary>
public enum GroupDisplay
{
    /// <summary>Expand in sidebars and drawers, drill into bars, use a flyout in tabs and rails.</summary>
    Auto,

    /// <summary>Expand branches in the navigation surface.</summary>
    Inline,

    /// <summary>Open an anchored tree of child sections.</summary>
    Flyout,

    /// <summary>Replace the visible menu level and return one level per Back.</summary>
    DrillDown,

    /// <summary>Show each section in its original order without headings.</summary>
    Flat
}
