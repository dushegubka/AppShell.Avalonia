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

    /// <summary>Replaces a section's entire non-modal stack with a registered page in a single transition.</summary>
    /// <typeparam name="TInput">The input type declared by the registered page.</typeparam>
    /// <param name="target">The generated target of the new root.</param>
    /// <param name="input">The value supplied to the new page's scope.</param>
    /// <param name="options">Page options. The selected section is used by default.</param>
    /// <param name="cancellationToken">Cancels the operation before Avalonia replaces the current page.</param>
    /// <returns>The navigation outcome, including <see cref="NavigationResult.UnknownPage"/> for an
    /// unregistered target and <see cref="NavigationResult.Rejected"/> for an open native modal.</returns>
    /// <remarks>
    /// <para>Before replacing the stack, AppShell checks each page from the top down to the root.
    /// On each page, <see cref="ShellPageContent.CanLeaveAsync"/> runs before <c>CanLeaveCommand</c>
    /// when both are set. The first refusal stops the checks, returns <see cref="NavigationResult.Rejected"/>
    /// and leaves the entire stack intact. Avalonia raises <c>Navigating</c> only on the current page.</para>
    /// <para>If page creation or a leave check throws, the original stack stays intact and the exception
    /// propagates. If <c>NavigatedFrom</c> or <c>NavigatedTo</c> throws after the replacement, AppShell
    /// finishes removing the old history and rethrows the original exception. The new page remains
    /// the root. Back cannot return to a removed page.</para>
    /// <para>If a hidden page throws from <c>NavigatedFrom</c> during removal, Avalonia 12.2.1 can
    /// expose a stale <c>NavigationStack</c> until the next stack change. Use <c>StackDepth</c> and
    /// <c>CurrentPage</c> to inspect the actual state in that case.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The caller canceled the operation before replacement.</exception>
    Task<NavigationResult> ReplaceStackAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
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
