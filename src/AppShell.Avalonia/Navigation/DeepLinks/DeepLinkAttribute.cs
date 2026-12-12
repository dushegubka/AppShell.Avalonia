namespace AppShell.Avalonia.Navigation.DeepLinks;

using global::AppShell.Avalonia.Navigation.Pages;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class DeepLinkAttribute : Attribute
{
    public DeepLinkAttribute(string pattern)
    {
        Pattern = pattern;
    }

    public string Pattern { get; }
    public string? Name { get; set; }
    public string? Section { get; set; }
    public ShellPageReuse Reuse { get; set; }

    /// <summary>For page links, compares the matched pattern and exact URI while opening.</summary>
    public ShellPageDuplicatePolicy DuplicatePolicy { get; set; }

    public bool ReturnToPreviousSectionOnBack { get; set; }
}
