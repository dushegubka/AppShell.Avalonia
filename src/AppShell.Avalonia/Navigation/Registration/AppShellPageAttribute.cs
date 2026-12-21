namespace AppShell.Avalonia.Navigation.Registration;

/// <summary>Includes the annotated page in the generated AppShell registration for the specified ViewModel.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class AppShellPageAttribute<TViewModel> : Attribute
    where TViewModel : class
{
    /// <summary>Stable persistence key. Leave unset to exclude this page. Result pages cannot be restored.</summary>
    public string? RestoreKey { get; set; }

    /// <summary>Increase when the input or state format changes. The default is 1.</summary>
    public int RestoreVersion { get; set; } = 1;

    /// <summary>Optional C# member name in AppShellPages. URI names are configured separately.</summary>
    public string? Name { get; set; }

    /// <summary>Optional name of a public target catalog in the project's root namespace.</summary>
    public string? ExportTo { get; set; }
}
