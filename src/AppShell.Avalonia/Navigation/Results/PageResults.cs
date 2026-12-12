namespace AppShell.Avalonia.Navigation.Results;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class PageResults
{
    private readonly AppShellSession _session;

    internal PageResults(AppShellSession session)
    {
        _session = session;
    }

    private const string ReuseWithResult = "A page opened with a result context must have its own navigation entry.";

    internal async Task<(NavigationResult Status, Task<ShellPageResult<TResult>> Completion)>
        OpenPageForResultAsync<TInput, TResult>(TInput input,
            Func<ShellPageContext<TInput, TResult>, ShellPageRequest> createRequest, PageSource source,
            CancellationToken openingCancellationToken)
    {
        var completion =
            new TaskCompletionSource<ShellPageResult<TResult>>(TaskCreationOptions.RunContinuationsAsynchronously);
        ShellSection? owner = null;
        Page? page = null;
        var closing = false;

        var context = new ShellPageContext<TInput, TResult>(input, CloseAsync);
        var request = createRequest(context);
        if (request.Options is { Reuse: not ShellPageReuse.AlwaysPush })
        {
            throw new ArgumentException(ReuseWithResult, nameof(ShellPageRequest.Options));
        }

        var opened = await PageOpening.OpenAsync(_session, request, openingCancellationToken, BindPage, source: source)
            .ConfigureAwait(false);
        var result = opened == NavigationResult.Completed
            ? completion.Task
            : Task.FromResult<ShellPageResult<TResult>>(new ShellPageResult<TResult>.NotOpened(opened));
        return (opened, result);

        Action BindPage(ShellSection section, Page target)
        {
            owner = section;
            page = target;

            return () =>
            {
                owner = null;
                page = null;

                if (_session.IsDisposed)
                {
                    Dismiss(ShellPageDismissal.HostClosed);
                }
                else if (!closing || section.NavigationStack.Contains(target))
                {
                    Dismiss(ShellPageDismissal.Dismissed);
                }
            };
        }

        void Dismiss(ShellPageDismissal reason) =>
            completion.TrySetResult(new ShellPageResult<TResult>.Closed(reason));

        Task<NavigationResult> CloseAsync(ShellPageResult<TResult> result) =>
            _session.Navigator.DispatchAsync(async host =>
            {
                if (owner is not { } section || page is not { } target ||
                    !ReferenceEquals(host.SelectedSection, section) ||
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
                    if (page is null)
                    {
                        Dismiss(ShellPageDismissal.Dismissed);
                    }
                }

                Task CancelIfUnavailable(NavigatingFromEventArgs args)
                {
                    if (!ReferenceEquals(_session.Attachment, attachment) ||
                        !ReferenceEquals(host.SelectedSection, section) ||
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
