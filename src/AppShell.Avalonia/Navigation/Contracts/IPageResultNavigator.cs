namespace AppShell.Avalonia.Navigation.Contracts;

using Pages;
using Registration;
using Results;

/// <summary>Open a page that can return a typed result. Only the opening can be cancelled by its caller.</summary>
public interface IPageResultNavigator
{
    /// <summary>Wait for opening only. To receive a result, call PushForResultAsync instead.</summary>
    Task<NavigationResult> PushAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target, TInput input,
        PageOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>Waits for the page to close. Cancellation applies only to opening the page.</summary>
    Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target,
        TInput input, PageOptions? options = null, CancellationToken openingCancellationToken = default);

    Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(TInput input,
        Func<PageContext<TInput, TResult>, ShellPageContent> contentFactory,
        CancellationToken openingCancellationToken = default);
}
