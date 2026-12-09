namespace AppShell.Avalonia;

public readonly record struct ShellSectionId(string Value)
{
    public override string ToString() => Value ?? string.Empty;
}

public sealed record ShellPageRequest(object Content, string? Title = null);

public sealed record NavigationSnapshot(
    ShellSectionId? Section,
    object? CurrentContent,
    bool CanGoBack);

public enum NavigationResult
{
    Completed,
    Rejected,
    NoHistory,
    UnknownSection,
    HostUnavailable
}

public interface IAppShellNavigation
{
    NavigationSnapshot Current { get; }
    bool CanGoBack { get; }
    event EventHandler<NavigationSnapshot>? Changed;

    Task<NavigationResult> SelectSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default);
    Task<NavigationResult> PushAsync(ShellPageRequest page, CancellationToken cancellationToken = default);
    Task<NavigationResult> GoBackAsync(CancellationToken cancellationToken = default);
    Task<NavigationResult> ResetSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default);
}
