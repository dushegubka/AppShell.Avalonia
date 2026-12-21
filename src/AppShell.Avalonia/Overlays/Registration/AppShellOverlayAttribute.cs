namespace AppShell.Avalonia.Overlays.Registration;

/// <summary>Includes the annotated view in the generated registration for interactive overlays.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class AppShellOverlayAttribute<TViewModel> : Attribute
    where TViewModel : class
{
    /// <summary>Optional C# member name in AppShellOverlays. URI names are configured separately.</summary>
    public string? Name { get; set; }

    /// <summary>Optional name of a public target catalog in the project's root namespace.</summary>
    public string? ExportTo { get; set; }
}
