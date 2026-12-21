namespace AppShell.Avalonia.Navigation.Contracts;

using Events;
using Sections;

public sealed record NavigationSnapshot(
    ShellSectionId? Section,
    object? CurrentContent,
    bool CanGoBack)
{
    /// <summary>
    /// Identifies the active page instance in this navigator, or is null when no page is active.
    /// Matches <see cref="PageDestination.InstanceId"/> in this navigator's events.
    /// </summary>
    public ShellPageInstanceId? CurrentPageId { get; init; }

    /// <summary>Whether this stack has a typed page to reopen.</summary>
    public bool CanGoForward { get; init; }
}
