namespace AppShell.Avalonia.Navigation.Contracts;

using global::Avalonia.Controls;
using DeepLinks;
using Events;
using Lifetimes;
using Pages;
using Registration;
using Results;
using Sections;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Toasts;

/// <summary>Navigation and presentations for the owning window or the current nested stack.</summary>
public interface INavigator
{
    /// <summary>The containing navigator, or null at the window root and before region attachment.</summary>
    INavigator? Parent { get; }

    /// <summary>The window navigator. Access before the first region attachment throws InvalidOperationException.</summary>
    INavigator Root { get; }

    NavigationSnapshot Current { get; }
    bool CanGoBack { get; }
    event EventHandler<NavigationSnapshot>? Changed;

    INavigationEvents NavigationEvents { get; }
    ShellDeepLinks Links { get; }
    IDialogService Dialogs { get; }
    IModalService Modals { get; }
    IBottomSheetService BottomSheets { get; }
    IPopupService Popups { get; }
    IToastService Toasts { get; }

    /// <summary>Section operations always belong to the owning window, including its leave guards.</summary>
    Task<NavigationResult> SelectSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default);

    Task<NavigationResult> ResetSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default);

    /// <summary>Handles overlays and the active branch. A refusal stops Back. Only NoHistory bubbles up.</summary>
    Task<NavigationResult> GoBackAsync(CancellationToken cancellationToken = default);

    Task<ShellPageScope?> GetCurrentPageAsync(CancellationToken cancellationToken = default);
    Task<NavigationResult> PopToAsync(ShellPageScope target, CancellationToken cancellationToken = default);

    Task<NavigationResult> PushAsync(ShellPageTarget target, PageOptions? options = null,
        CancellationToken cancellationToken = default);

    Task<NavigationResult> ReplaceAsync(ShellPageTarget target, PageOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <inheritdoc cref="ReplaceStackAsync(ShellPageRequest,CancellationToken)"/>
    Task<NavigationResult> ReplaceStackAsync(ShellPageTarget target, PageOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>Open a prepared ShellPageContent or a deferred request including leave checks and lifetime.</summary>
    Task<NavigationResult> PushAsync(ShellPageRequest page, CancellationToken cancellationToken = default);

    Task<NavigationResult> PushAsync<TPage>(PageOptions? options = null, CancellationToken cancellationToken = default)
        where TPage : Page;

    Task<NavigationResult> PushViewModelAsync<TModel>(PageOptions? options = null,
        CancellationToken cancellationToken = default) where TModel : class;

    /// <summary>Display an existing model. Its lifetime remains with the caller. Use PushAsync for generated addresses.</summary>
    Task<NavigationResult> PushViewModelAsync(object viewModel, PageOptions? options = null,
        string? title = null, Func<CancellationToken, ValueTask<bool>>? canLeave = null,
        CancellationToken cancellationToken = default);

    Task<NavigationResult> PushAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        PageOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>Wait for opening only. To receive a result, call PushForResultAsync instead.</summary>
    Task<NavigationResult> PushAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target, TInput input,
        PageOptions? options = null, CancellationToken cancellationToken = default);

    Task<NavigationResult> ReplaceAsync(ShellPageRequest page, CancellationToken cancellationToken = default);

    Task<NavigationResult> ReplaceAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        PageOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>Replaces a section's entire non-modal stack with one new root in a single transition.</summary>
    /// <param name="page">The new root and its options. The selected section is used by default.</param>
    /// <param name="cancellationToken">Cancels the operation before Avalonia replaces the current page.</param>
    /// <returns>The navigation outcome. An open native modal also returns <see cref="NavigationResult.Rejected"/>.</returns>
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
    Task<NavigationResult> ReplaceStackAsync(ShellPageRequest page, CancellationToken cancellationToken = default);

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
        PageOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>Waits for the page to close. Cancellation applies only to opening the page.</summary>
    Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target,
        TInput input, PageOptions? options = null, CancellationToken openingCancellationToken = default);

    Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(TInput input,
        Func<PageContext<TInput, TResult>, ShellPageContent> contentFactory,
        CancellationToken openingCancellationToken = default);
}
