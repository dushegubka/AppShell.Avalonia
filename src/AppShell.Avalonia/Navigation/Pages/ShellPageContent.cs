namespace AppShell.Avalonia.Navigation;

public sealed record ShellPageContent(
    object Content,
    string? Title = null,
    IAsyncDisposable? Lifetime = null,
    Func<CancellationToken, ValueTask<bool>>? CanLeaveAsync = null);
