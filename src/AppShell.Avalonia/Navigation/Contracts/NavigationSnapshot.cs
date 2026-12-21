namespace AppShell.Avalonia.Navigation.Contracts;

using global::AppShell.Avalonia.Navigation.Sections;

public sealed record NavigationSnapshot(
    ShellSectionId? Section,
    object? CurrentContent,
    bool CanGoBack)
{
    /// <summary>Whether this stack has a typed page to reopen.</summary>
    public bool CanGoForward { get; init; }
}
