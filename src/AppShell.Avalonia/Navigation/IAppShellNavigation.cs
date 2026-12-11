namespace AppShell.Avalonia.Navigation;

public readonly record struct ShellSectionId(string Value)
{
    public override string ToString() => Value ?? string.Empty;
}

public sealed class ShellPageRequest
{
    private readonly Func<CancellationToken, ValueTask<ShellPageContent>> _create;

    public ShellPageRequest(object content, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        _create = _ => ValueTask.FromResult(new ShellPageContent(content, title));
    }

    public ShellPageRequest(Func<CancellationToken, ValueTask<ShellPageContent>> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        _create = create;
    }

    public ShellPageOptions? Options { get; init; }

    internal ValueTask<ShellPageContent> CreateAsync(CancellationToken cancellationToken) => _create(cancellationToken);
}

public sealed record ShellPageContent(
    object Content,
    string? Title = null,
    IAsyncDisposable? Lifetime = null,
    Func<CancellationToken, ValueTask<bool>>? CanLeaveAsync = null);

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
    HostUnavailable,
    UnknownPage,
    InputRequired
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

/// <summary>Works with individual page instances in the selected section.</summary>
public interface IAppShellStackNavigation : IAppShellNavigation
{
    Task<ShellPageScope?> GetCurrentPageAsync(CancellationToken cancellationToken = default);
    Task<NavigationResult> PopToAsync(ShellPageScope target, CancellationToken cancellationToken = default);
    Task<NavigationResult> ReplaceAsync(ShellPageRequest page, CancellationToken cancellationToken = default);
}
