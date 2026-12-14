namespace AppShell.Avalonia.Navigation.Pages;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Results;

public sealed class PageContext<TInput, TResult>
{
    private Func<ShellPageResult<TResult>, Task<NavigationResult>>? _closeAsync;
    private WeakReference<PageResults>? _previousOwner;

    internal PageContext(TInput input, Func<ShellPageResult<TResult>, Task<NavigationResult>> closeAsync)
    {
        Input = input;
        _closeAsync = closeAsync;
    }

    public TInput Input { get; }

    /// <summary>Closes this page with a result if it is the active page and its navigation guard allows leaving.</summary>
    public Task<NavigationResult> CompleteAsync(TResult value) =>
        CloseAsync(new ShellPageResult<TResult>.Completed(value));

    /// <summary>Closes this page without a result if it is the active page and its navigation guard allows leaving.</summary>
    public Task<NavigationResult> CancelAsync() =>
        CloseAsync(new ShellPageResult<TResult>.Closed(ShellPageDismissal.Cancelled));

    internal void Detach(WeakReference<PageResults> owner)
    {
        _previousOwner = owner;
        Volatile.Write(ref _closeAsync, null);
    }

    private Task<NavigationResult> CloseAsync(ShellPageResult<TResult> result)
    {
        if (Volatile.Read(ref _closeAsync) is { } close)
        {
            return close(result);
        }

        // Preserve rejection events for late commands without keeping the window alive.
        return _previousOwner?.TryGetTarget(out var owner) == true
            ? owner.RejectDetachedAsync()
            : Task.FromResult(NavigationResult.HostUnavailable);
    }
}
