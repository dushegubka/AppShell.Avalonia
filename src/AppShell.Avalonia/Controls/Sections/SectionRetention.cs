namespace AppShell.Avalonia.Controls.Sections;

/// <summary>Controls the lifetime of a section stack created from a root page factory.</summary>
public enum SectionRetention
{
    /// <summary>Preserve the stack across selections.</summary>
    KeepAlive,

    /// <summary>Release the stack on leaving and create a fresh root on return.</summary>
    ReleaseOnLeave
}
