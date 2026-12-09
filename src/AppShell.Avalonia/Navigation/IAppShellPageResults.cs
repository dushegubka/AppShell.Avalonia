namespace AppShell.Avalonia.Navigation;

public enum ShellPageDismissal
{
    Cancelled,
    Dismissed,
    HostClosed
}

public abstract record ShellPageResult<TResult>
{
    private ShellPageResult()
    {
    }

    public sealed record Completed(TResult Value) : ShellPageResult<TResult>;
    public sealed record Closed(ShellPageDismissal Reason) : ShellPageResult<TResult>;
    public sealed record NotOpened(NavigationResult Reason) : ShellPageResult<TResult>;
}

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
    public Task<NavigationResult> CompleteAsync(TResult value) => _closeAsync(new ShellPageResult<TResult>.Completed(value));

    /// <summary>Closes this page without a result if it is the active page and its navigation guard allows leaving.</summary>
    public Task<NavigationResult> CancelAsync() => _closeAsync(new ShellPageResult<TResult>.Closed(ShellPageDismissal.Cancelled));
}

public interface IAppShellPageResults
{
    /// <summary>Opens a page in the active section and waits for it to leave the stack.</summary>
    /// <param name="input">The input supplied to the page's context.</param>
    /// <param name="contentFactory">Creates the page content from its input and result context.</param>
    /// <param name="openingCancellationToken">Cancels opening the page. After it opens, the result follows the page's lifetime.</param>
    Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(TInput input,
        Func<ShellPageContext<TInput, TResult>, ShellPageContent> contentFactory,
        CancellationToken openingCancellationToken = default);
}
