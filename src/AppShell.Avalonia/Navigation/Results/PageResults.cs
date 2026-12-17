namespace AppShell.Avalonia.Navigation.Results;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class PageResults
{
    private readonly NavigationContext _session;
    private WeakReference<PageResults>? _weakSelf;

    internal PageResults(NavigationContext session)
    {
        _session = session;
    }

    private WeakReference<PageResults> WeakSelf => _weakSelf ??
                                                   LazyInitializer.EnsureInitialized(ref _weakSelf,
                                                       () => new WeakReference<PageResults>(this));

    internal Task<NavigationResult> RejectDetachedAsync() =>
        _session.Navigator.DispatchAsync(static _ => Task.FromResult(NavigationResult.Rejected),
            CancellationToken.None);

    private const string ReuseWithResult = "A page opened with a result context must have its own navigation entry.";

    internal Task<(NavigationResult Status, Task<ShellPageResult<TResult>> Completion)>
        OpenPageForResultAsync<TInput, TResult>(TInput input,
            Func<PageContext<TInput, TResult>, ShellPageRequest> createRequest, PageSource source,
            CancellationToken openingCancellationToken)
    {
        var completion =
            new TaskCompletionSource<ShellPageResult<TResult>>(TaskCreationOptions.RunContinuationsAsynchronously);
        NavigationPage? owner = null;
        Page? page = null;
        var closing = false;

        var context = new PageContext<TInput, TResult>(input, CloseAsync);
        var request = createRequest(context);
        if (request.Options is { Reuse: not ShellPageReuse.AlwaysPush })
        {
            throw new ArgumentException(ReuseWithResult, nameof(ShellPageRequest.Options));
        }

        if (request.Options is { DuplicatePolicy: not ShellPageDuplicatePolicy.Allow })
        {
            // No page belongs to a skipped caller. Only Join shares the original result task.
            return _session.Navigator.PendingOpenings.RunAsync(_session, request, PageOperation.Push,
                OpenWithResultAsync,
                static status => Task.FromResult((status, Task.FromResult<ShellPageResult<TResult>>(
                    new ShellPageResult<TResult>.NotOpened(status)))), openingCancellationToken);
        }

        return OpenWithResultAsync();

        async Task<(NavigationResult, Task<ShellPageResult<TResult>>)> OpenWithResultAsync()
        {
            try
            {
                var status = await PageOpening
                    .OpenAsync(_session, request, openingCancellationToken, BindPage, source: source)
                    .ConfigureAwait(false);
                return (status, status == NavigationResult.Completed
                    ? completion.Task
                    : Task.FromResult<ShellPageResult<TResult>>(new ShellPageResult<TResult>.NotOpened(status)));
            }
            finally
            {
                // A failed factory can expose the context before the page is bound.
                if (page is null)
                {
                    context.Detach(WeakSelf);
                }
            }
        }

        Action BindPage(NavigationPage section, Page target)
        {
            owner = section;
            page = target;

            return () =>
            {
                owner = null;
                page = null;
                context.Detach(WeakSelf);

                if (_session.IsDisposed)
                {
                    Dismiss(ShellPageDismissal.HostClosed);
                }
                else if (!closing || (_session.Region?.Host ?? section).NavigationStack.Contains(target))
                {
                    Dismiss(ShellPageDismissal.Dismissed);
                }
            };
        }

        void Dismiss(ShellPageDismissal reason) =>
            completion.TrySetResult(new ShellPageResult<TResult>.Closed(reason));

        // The removal callback can clear the captured page while PopPageAsync is awaiting.
        void DismissIfRemoved()
        {
            if (page is null)
            {
                Dismiss(ShellPageDismissal.Dismissed);
            }
        }

        Task<NavigationResult> CloseAsync(ShellPageResult<TResult> result) =>
            _session.Navigator.DispatchAsync(async _ =>
            {
                if ((_session.Region?.Host ?? owner) is not { } section || page is not { } target ||
                    !ReferenceEquals(_session.CurrentStack, section) ||
                    !ReferenceEquals(section.CurrentPage, target) || section.ModalStack.Count > 0)
                {
                    return NavigationResult.Rejected;
                }

                var attachment = _session.Attachment;
                target.Navigating += CancelIfUnavailable;
                closing = true;
                try
                {
                    if (!ReferenceEquals(await _session.Navigator.PopPageAsync(section), target))
                    {
                        return NavigationResult.Rejected;
                    }

                    return completion.TrySetResult(result) ? NavigationResult.Completed : NavigationResult.Rejected;
                }
                finally
                {
                    target.Navigating -= CancelIfUnavailable;
                    closing = false;
                    DismissIfRemoved();
                }

                Task CancelIfUnavailable(NavigatingFromEventArgs args)
                {
                    if (!ReferenceEquals(_session.Attachment, attachment) ||
                        !ReferenceEquals(_session.CurrentStack, section) ||
                        !ReferenceEquals(page, target) ||
                        !ReferenceEquals(section.CurrentPage, target) || section.ModalStack.Count > 0)
                    {
                        args.Cancel = true;
                    }

                    return Task.CompletedTask;
                }
            }, CancellationToken.None);
    }
}
