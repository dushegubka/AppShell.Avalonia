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

    /// <summary>Open a generated target with its typed input and await the page result.</summary>
    /// <returns>Completed carries the value, Closed reports dismissal, and NotOpened reports the navigation refusal.</returns>
    /// <remarks>The target supplies both generic types. The token only cancels opening.
    /// Use PushAsync if the caller only needs to know whether the page opened.</remarks>
    /// <example><code>var result = await nav.PushForResultAsync(AppShellPages.Picker, input);</code></example>
    Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target,
        TInput input, PageOptions? options = null, CancellationToken openingCancellationToken = default);

    /// <summary>Build a page directly from a typed context and await its result without registering a target.</summary>
    /// <remarks>Complete or cancel through the supplied context. The token only cancels opening.</remarks>
    Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(TInput input,
        Func<PageContext<TInput, TResult>, ShellPageContent> contentFactory,
        CancellationToken openingCancellationToken = default);
}
