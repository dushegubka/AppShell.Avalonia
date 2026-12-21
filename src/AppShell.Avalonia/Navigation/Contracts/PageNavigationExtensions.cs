namespace AppShell.Avalonia.Navigation.Contracts;

using System.Runtime.CompilerServices;
using global::Avalonia.Controls;
using Pages;
using Registration;
using Results;

/// <summary>Open a page, replace the top or replace the stack of a window or region.</summary>
public static class PageNavigationExtensions
{
    extension(INavigator nav)
    {
        /// <summary>Push a page of the given type using the default page options.</summary>
        public Task<NavigationResult> PushAsync<TPage>(CancellationToken cancellationToken) where TPage : Page =>
            nav.PushAsync<TPage>(cancellationToken: cancellationToken);

        /// <summary>Push a view model of the given type using the default page options.</summary>
        public Task<NavigationResult> PushViewModelAsync<TModel>(CancellationToken cancellationToken)
            where TModel : class =>
            nav.PushViewModelAsync<TModel>(cancellationToken: cancellationToken);

        /// <summary>Display an existing model using the default page options.</summary>
        public Task<NavigationResult> PushViewModelAsync(object viewModel, CancellationToken cancellationToken) =>
            nav.PushViewModelAsync(viewModel, cancellationToken: cancellationToken);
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

        // Prefer the existing PageOptions overload for positional default literals.
        /// <summary>Push a registered page. Use the default page options.</summary>
        [OverloadResolutionPriority(-1)]
        public Task<NavigationResult> PushAsync(ShellPageTarget target, CancellationToken cancellationToken) =>
            nav.PushAsync(target, null, cancellationToken);

        /// <summary>Push a registered page with typed input and default page options.</summary>
        [OverloadResolutionPriority(-1)]
        public Task<NavigationResult> PushAsync<TInput>(
            ShellPageTarget<TInput> target, TInput input, CancellationToken cancellationToken) =>
            nav.PushAsync(target, input, null, cancellationToken);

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

        /// <summary>Replace the top page. Use the default page options.</summary>
        [OverloadResolutionPriority(-1)]
        public Task<NavigationResult> ReplaceAsync(ShellPageTarget target, CancellationToken cancellationToken) =>
            nav.ReplaceAsync(target, null, cancellationToken);

        /// <summary>Replace the top page with typed input and default page options.</summary>
        [OverloadResolutionPriority(-1)]
        public Task<NavigationResult> ReplaceAsync<TInput>(
            ShellPageTarget<TInput> target, TInput input, CancellationToken cancellationToken) =>
            nav.ReplaceAsync(target, input, null, cancellationToken);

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

        /// <summary>Replace the entire stack after all pages allow leaving. Use the default page options.</summary>
        [OverloadResolutionPriority(-1)]
        public Task<NavigationResult> ReplaceStackAsync(ShellPageTarget target, CancellationToken cancellationToken) =>
            nav.ReplaceStackAsync(target, null, cancellationToken);

        /// <summary>Replace the stack with a typed root after all pages allow leaving.</summary>
        [OverloadResolutionPriority(-1)]
        public Task<NavigationResult> ReplaceStackAsync<TInput>(
            ShellPageTarget<TInput> target, TInput input, CancellationToken cancellationToken) =>
            nav.ReplaceStackAsync(target, input, null, cancellationToken);
    }

    extension(IPageResultNavigator nav)
    {
        /// <summary>Open a result page using default options. Wait only for opening.</summary>
        public Task<NavigationResult> PushAsync<TInput, TResult>(
            ShellPageTarget<TInput, TResult> target, TInput input, CancellationToken cancellationToken) =>
            nav.PushAsync(target, input, null, cancellationToken);

        /// <summary>Await a typed result using default options. The token cancels only the opening.</summary>
        public Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(
            ShellPageTarget<TInput, TResult> target, TInput input, CancellationToken openingCancellationToken) =>
            nav.PushForResultAsync(target, input, null, openingCancellationToken);
    }
}
