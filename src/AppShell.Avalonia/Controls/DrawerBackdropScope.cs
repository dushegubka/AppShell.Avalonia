namespace AppShell.Avalonia.Controls;

/// <summary>Area behind a drawer that can be shaded by its backdrop brush.</summary>
public enum DrawerBackdropScope
{
    /// <summary>Cover the drawer host, including the main navigation, leaving the shell frame accessible.</summary>
    Content,

    /// <summary>Extend the backdrop to the bounds of the owning AppShell, including its header and footer.</summary>
    Shell
}
