namespace AppShell.Avalonia.Navigation.Results;

using global::AppShell.Avalonia.Navigation.Contracts;

public sealed class ShellPageContext<TInput, TResult>
{
    private readonly Func<ShellPageResult<TResult>, Task<NavigationResult>> _closeAsync;

    internal ShellPageContext(TInput input, Func<ShellPageResult<TResult>, Task<NavigationResult>> closeAsync)
    {
        Input = input;
        _closeAsync = closeAsync;
    }

    public TInput Input { get; }

    /// <summary>Closes this page with a result if it is the active page and its navigation guard allows leaving.</summary>
    public Task<NavigationResult> CompleteAsync(TResult value) =>
        _closeAsync(new ShellPageResult<TResult>.Completed(value));

    /// <summary>Closes this page without a result if it is the active page and its navigation guard allows leaving.</summary>
    public Task<NavigationResult> CancelAsync() =>
        _closeAsync(new ShellPageResult<TResult>.Closed(ShellPageDismissal.Cancelled));
}
