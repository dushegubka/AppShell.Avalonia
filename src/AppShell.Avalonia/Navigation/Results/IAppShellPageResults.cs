namespace AppShell.Avalonia.Navigation.Results;

using global::AppShell.Avalonia.Navigation.Pages;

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
