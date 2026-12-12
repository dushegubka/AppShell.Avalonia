namespace AppShell.Avalonia.Navigation.Contracts;

using System.Runtime.CompilerServices;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Results;

/// <summary>Opens pages by ViewModel type or from an existing ViewModel.</summary>
public interface IAppShellViewModelNavigation
{
    /// <summary>Opens the mapped page through DI for the specified ViewModel type.</summary>
    Task<NavigationResult> PushViewModelAsync<TViewModel>(CancellationToken cancellationToken = default)
        where TViewModel : class;

    /// <summary>Displays the supplied ViewModel, whose lifetime remains with its owner.</summary>
    Task<NavigationResult> PushViewModelAsync(object viewModel, CancellationToken cancellationToken = default);

    [OverloadResolutionPriority(-1)]
    Task<NavigationResult> PushViewModelAsync<TViewModel>(ShellPageOptions options,
        CancellationToken cancellationToken = default) where TViewModel : class => throw new NotSupportedException();

    [OverloadResolutionPriority(-1)]
    Task<NavigationResult> PushViewModelAsync(object viewModel, ShellPageOptions options,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    /// <summary>Opens a registered page and injects its input into the page scope.</summary>
    Task<NavigationResult> PushAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        ShellPageOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    /// <summary>Opens a registered page with input and returns once the page has opened.</summary>
    Task<NavigationResult> PushAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target, TInput input,
        ShellPageOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    /// <summary>Opens a registered page and waits for the result of this opening.</summary>
    Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target,
        TInput input, ShellPageOptions? options = null, CancellationToken openingCancellationToken = default) =>
        throw new NotSupportedException();
}
