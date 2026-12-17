namespace AppShell.Avalonia.Navigation.Contracts;

using System.ComponentModel;
using Lifetimes;
using Pages;
using Registration;

/// <summary>Open a page, replace the top or replace the stack of a window or region.</summary>
public static class PageNavigationExtensions
{
    extension(INavigator nav)
    {
        /// <summary>Use GetCurrentPageScopeAsync to obtain this page's scope.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public Task<ShellPageScope?> GetCurrentPageAsync(CancellationToken cancellationToken = default) =>
            nav.GetCurrentPageScopeAsync(cancellationToken);
    }

    extension(IPageNavigator nav)
    {
        /// <summary>Push a page onto the current stack.</summary>
        public Task<NavigationResult> PushAsync(
            ShellPageRequest page, CancellationToken cancellationToken = default) =>
            nav.NavigateAsync(PageOperation.Push, page, cancellationToken);

        /// <summary>Push a page onto the current stack.</summary>
        public Task<NavigationResult> PushAsync(
            ShellPageTarget target, PageOptions? options = null,
            CancellationToken cancellationToken = default) =>
            nav.NavigateAsync(PageOperation.Push, target, options, cancellationToken);

        /// <summary>Push a page onto the current stack.</summary>
        public Task<NavigationResult> PushAsync<TInput>(
            ShellPageTarget<TInput> target, TInput input,
            PageOptions? options = null, CancellationToken cancellationToken = default) =>
            nav.NavigateAsync(PageOperation.Push, target, input, options, cancellationToken);

        /// <summary>Replace the top page without growing the stack. Reuse is not supported.</summary>
        public Task<NavigationResult> ReplaceAsync(
            ShellPageRequest page, CancellationToken cancellationToken = default) =>
            nav.NavigateAsync(PageOperation.Replace, page, cancellationToken);

        /// <summary>Replace the top page without growing the stack. Reuse is not supported.</summary>
        public Task<NavigationResult> ReplaceAsync(
            ShellPageTarget target, PageOptions? options = null,
            CancellationToken cancellationToken = default) =>
            nav.NavigateAsync(PageOperation.Replace, target, options, cancellationToken);

        /// <summary>Replace the top page without growing the stack. Reuse is not supported.</summary>
        public Task<NavigationResult> ReplaceAsync<TInput>(
            ShellPageTarget<TInput> target, TInput input,
            PageOptions? options = null, CancellationToken cancellationToken = default) =>
            nav.NavigateAsync(PageOperation.Replace, target, input, options, cancellationToken);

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
        public Task<NavigationResult> ReplaceStackAsync(
            ShellPageRequest page, CancellationToken cancellationToken = default) =>
            nav.NavigateAsync(PageOperation.ReplaceStack, page, cancellationToken);

        /// <summary>Replace the entire stack with a registered root after all pages allow leaving.</summary>
        public Task<NavigationResult> ReplaceStackAsync(
            ShellPageTarget target, PageOptions? options = null,
            CancellationToken cancellationToken = default) =>
            nav.NavigateAsync(PageOperation.ReplaceStack, target, options, cancellationToken);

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
        public Task<NavigationResult> ReplaceStackAsync<TInput>(
            ShellPageTarget<TInput> target, TInput input,
            PageOptions? options = null, CancellationToken cancellationToken = default) =>
            nav.NavigateAsync(PageOperation.ReplaceStack, target, input, options, cancellationToken);
    }
}
