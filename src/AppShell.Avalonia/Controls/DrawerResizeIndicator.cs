namespace AppShell.Avalonia.Controls;

/// <summary>Visibility of the resize indicator in the built-in drawer template.
/// The drag target and keyboard resizing remain available in all modes.</summary>
public enum DrawerResizeIndicator
{
    /// <summary>Always show top and bottom indicators. At the sides, follow touch or pen input
    /// with a persistent indicator and mouse input with a hover or keyboard focus indicator.</summary>
    Auto,

    /// <summary>Show the indicator even at rest.</summary>
    Always,

    /// <summary>Show the indicator on pointer hover, drag or keyboard focus.</summary>
    OnInteraction,

    /// <summary>Hide the visual indicator even while resizing.</summary>
    Never
}
