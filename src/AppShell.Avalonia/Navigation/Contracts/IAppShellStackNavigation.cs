namespace AppShell.Avalonia.Navigation.Contracts;

using global::AppShell.Avalonia.Navigation.Lifetimes;
using global::AppShell.Avalonia.Navigation.Pages;

/// <summary>Works with individual page instances in the selected section.</summary>
public interface IAppShellStackNavigation : IAppShellNavigation
{
    Task<ShellPageScope?> GetCurrentPageAsync(CancellationToken cancellationToken = default);
    Task<NavigationResult> PopToAsync(ShellPageScope target, CancellationToken cancellationToken = default);
    Task<NavigationResult> ReplaceAsync(ShellPageRequest page, CancellationToken cancellationToken = default);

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
    Task<NavigationResult> ReplaceStackAsync(ShellPageRequest page, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}
