namespace AppShell.Avalonia.Navigation.Contracts;

using global::Avalonia.Controls;
using Pages;
using Registration;

/// <summary>Open and replace pages through the PushAsync, ReplaceAsync and ReplaceStackAsync extensions.</summary>
/// <remarks>Import AppShell.Avalonia.Navigation.Contracts when the AppShell generator is disabled.
/// Implement the three overloads explicitly. Consumers choose the operation by method name.</remarks>
public interface IPageNavigator
{
    /// <summary>Open a registered page by its view type. An explicit DI registration takes precedence.</summary>
    /// <remarks>Use the typed target to supply input or disambiguate a shared view.
    /// Navigators without a registry return UnknownPage.</remarks>
    Task<NavigationResult> PushAsync<TPage>(PageOptions? options = null, CancellationToken cancellationToken = default)
        where TPage : Page => Unregistered(cancellationToken);

    /// <summary>Open a registered ViewModel. Navigators without a registry return UnknownPage.</summary>
    Task<NavigationResult> PushViewModelAsync<TViewModel>(PageOptions? options = null,
        CancellationToken cancellationToken = default) where TViewModel : class => Unregistered(cancellationToken);

    /// <summary>Display an existing ViewModel. Its lifetime remains with the caller.</summary>
    Task<NavigationResult> PushViewModelAsync(object viewModel, PageOptions? options = null,
        string? title = null, Func<CancellationToken, ValueTask<bool>>? canLeave = null,
        CancellationToken cancellationToken = default)
    {
        ShellPageRequest.ValidateContent(viewModel);
        var content = new ShellPageContent(viewModel, title, CanLeaveAsync: canLeave);
        return NavigateAsync(PageOperation.Push, new ShellPageRequest(content) { Options = options },
            cancellationToken);
    }

    private static Task<NavigationResult> Unregistered(CancellationToken token) =>
        token.IsCancellationRequested
            ? Task.FromCanceled<NavigationResult>(token)
            : Task.FromResult(NavigationResult.UnknownPage);

    protected internal Task<NavigationResult> NavigateAsync(
        PageOperation operation, ShellPageRequest page,
        CancellationToken cancellationToken = default);

    protected internal Task<NavigationResult> NavigateAsync(
        PageOperation operation, ShellPageTarget target,
        PageOptions? options = null, CancellationToken cancellationToken = default);

    protected internal Task<NavigationResult> NavigateAsync<TInput>(
        PageOperation operation, ShellPageTarget<TInput> target, TInput input,
        PageOptions? options = null, CancellationToken cancellationToken = default);
}
