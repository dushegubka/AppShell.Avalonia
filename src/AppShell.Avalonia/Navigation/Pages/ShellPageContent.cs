namespace AppShell.Avalonia.Navigation.Pages;

public sealed record ShellPageContent(
    object Content,
    string? Title = null,
    IAsyncDisposable? Lifetime = null,
    Func<CancellationToken, ValueTask<bool>>? CanLeaveAsync = null)
{
    internal State.RememberedPage? Registration { get; init; }
}
