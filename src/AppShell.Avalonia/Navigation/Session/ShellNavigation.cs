namespace AppShell.Avalonia.Navigation.Session;

using global::AppShell.Avalonia.Notifications;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using Events;
using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Navigation.Lifetimes;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Navigation.Sections;

internal sealed class ShellNavigation
{
    private readonly NavigationContext _session;

    private readonly PageResults _results;
    private SectionNavigation? _sections;
    internal SectionNavigation Sections => _sections ??= new SectionNavigation(_session);
    internal void ClearPreviousSections() => _sections?.ClearPreviousSections();

    internal bool IsBlockedByCallback => _gate.CurrentCount == 0 &&
                                         NavigationCallback.ActiveWindow is { } source &&
                                         ReferenceEquals(source, _session.WindowSession);

    internal bool IsBusy => _gate.CurrentCount == 0;

    private readonly SemaphoreSlim _gate = new(1, 1);

    private PendingPageOpenings? _pendingOpenings;

    internal PendingPageOpenings PendingOpenings => LazyInitializer.EnsureInitialized(ref _pendingOpenings);

    private NavigationSnapshot _current = new(null, null, false);
    private bool _publishing;

    public ShellNavigation(NavigationContext session)
    {
        _session = session;
        _results = new PageResults(session);
    }

    internal void ClearSubscribers() => Changed = null;

    internal void BeginSelection() => _pendingOpenings?.BeginSelection();

    internal NavigationPage? ExplicitPopSection { get; private set; }

    public NavigationSnapshot Current => Volatile.Read(ref _current);

    public bool CanGoBack => Current.CanGoBack;

    internal Task<NavigationResult> GoForwardAsync(CancellationToken token) =>
        DispatchAsync(host => _session.History is { } history
            ? history.OpenAsync(_session, host, token)
            : Task.FromResult(NavigationResult.NoHistory), token);

    public event EventHandler<NavigationSnapshot>? Changed;

    public Task<NavigationResult> SelectSectionAsync(ShellSectionId section,
        CancellationToken cancellationToken = default) =>
        DispatchAsync(async host =>
        {
            if (!SectionNavigation.TryFindSection(host, section, out var index, out _) ||
                host.ItemsView[index] is not { } item)
            {
                return NavigationResult.UnknownSection;
            }

            return await Sections.SelectItemAsync(host, item, cancellationToken);
        }, cancellationToken, changesSection: true);

    internal Task<NavigationResult> SelectItemAsync(object item, bool reselect) =>
        DispatchAsync(host => Sections.SelectItemAsync(host, item, CancellationToken.None, reselect),
            CancellationToken.None, changesSection: true);

    public async Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(TInput input,
        Func<PageContext<TInput, TResult>, ShellPageContent> contentFactory,
        CancellationToken openingCancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contentFactory);
        var opening = await _results.OpenPageForResultAsync<TInput, TResult>(input,
            context => new ShellPageRequest(_ => ValueTask.FromResult(contentFactory(context))),
            PageSource.Request, openingCancellationToken).ConfigureAwait(false);
        return await opening.Completion.ConfigureAwait(false);
    }

    internal Task<(NavigationResult Status, Task<ShellPageResult<TResult>> Completion)>
        OpenRegisteredForResultAsync<TInput, TResult>(TInput input,
            Func<PageContext<TInput, TResult>, ShellPageRequest> createRequest,
            CancellationToken cancellationToken) =>
        _results.OpenPageForResultAsync(input, createRequest, PageSource.Di, cancellationToken);

    internal Task<(NavigationResult Status, Task<ShellPageResult<TResult>> Completion)>
        OpenLocalResultAsync<TInput, TResult>(TInput input,
            Func<PageContext<TInput, TResult>, ShellPageRequest> createRequest, CancellationToken token) =>
        _results.OpenPageForResultAsync(input, createRequest, PageSource.MappingFactory, token);

    public async Task<ShellPageScope?> GetCurrentPageScopeAsync(CancellationToken cancellationToken = default) =>
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return _session.CurrentStack is { } section &&
                   NavigationContext.ActivePageOf(section) is { } page
                ? _session.Pages.GetScope(section, page, _session.Overlays)
                : null;
        });

    public Task<NavigationResult> PopToAsync(ShellPageScope target, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        return DispatchAsync(async host =>
        {
            if (_session.CurrentStack is not { } section || target.Page is not { } page ||
                !_session.Pages.Owns(target, page) || !section.HasStackPage(page))
            {
                return NavigationResult.UnknownPage;
            }

            return await PopToPageAsync(host, section, page, cancellationToken, target);
        }, cancellationToken);
    }

    internal async Task<NavigationResult> PopToPageAsync(AppShell host, NavigationPage section, Page page,
        CancellationToken cancellationToken, ShellPageScope? target = null)
    {
        if (section.ModalStack.Count > 0)
        {
            return NavigationResult.Rejected;
        }

        var attachment = _session.Attachment!.Token;
        var origin = section.CurrentPage;
        if (origin is null)
        {
            return NavigationResult.UnknownPage;
        }

        using var guardCancellation =
            PageLeaveGuard.ObserveCancellation(_session.Pages, origin, cancellationToken, attachment);
        using var range = PageRemovalGuard.Observe(_session, section, page, cancellationToken);
        origin.Navigating += CancelIfUnavailable;
        ExplicitPopSection = section;
        try
        {
            if (_session.Pages.GetOptions(origin)?.Transitions is { } transitions)
            {
                await section.PopToPageAsync(page, transitions.Back);
            }
            else
            {
                await section.PopToPageAsync(page);
            }

            if (ReferenceEquals(section.CurrentPage, page))
            {
                return NavigationResult.Completed;
            }

            cancellationToken.ThrowIfCancellationRequested();
            return attachment.IsCancellationRequested ? NavigationResult.HostUnavailable : NavigationResult.Rejected;
        }
        finally
        {
            ExplicitPopSection = null;
            origin.Navigating -= CancelIfUnavailable;
        }

        Task CancelIfUnavailable(NavigatingFromEventArgs args)
        {
            if (cancellationToken.IsCancellationRequested || attachment.IsCancellationRequested ||
                !ReferenceEquals(section, _session.CurrentStack) || !ReferenceEquals(origin, section.CurrentPage) ||
                section.ModalStack.Count > 0 || target is not null && !ReferenceEquals(page, target.Page) ||
                !section.HasStackPage(page))
            {
                args.Cancel = true;
            }

            return Task.CompletedTask;
        }
    }

    public Task<NavigationResult> GoBackAsync(CancellationToken cancellationToken = default) =>
        Dispatcher.UIThread.CheckAccess()
            ? GoBackOnUiThreadAsync(cancellationToken)
            : DispatchBackAsync(cancellationToken);

    private async Task<NavigationResult> DispatchBackAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (_session.IsDisposed)
        {
            return _session.Reject(NavigationResult.HostUnavailable);
        }

        if (!_session.Queue.TryReserve())
        {
            return _session.Reject(NavigationResult.QueueFull);
        }

        // Reserve only until the UI can route Back. A stack transition then uses the normal gate.
        var waiting = true;
        try
        {
            var operation = await Dispatcher.UIThread.InvokeAsync<Task<NavigationResult>>(() =>
            {
                _session.Queue.Release();
                waiting = false;
                return GoBackOnUiThreadAsync(token);
            }, DispatcherPriority.Normal, token).GetTask().ConfigureAwait(false);
            return await operation.ConfigureAwait(false);
        }
        finally
        {
            if (waiting)
            {
                _session.Queue.Release();
            }
        }
    }

    private Task<NavigationResult> GoBackOnUiThreadAsync(CancellationToken cancellationToken) =>
        _session.Regions is { } regions
            ? regions.GoBackAsync(cancellationToken)
            : GoBackInStackAsync(cancellationToken);

    internal async Task<NavigationResult> GoBackInStackAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_session.TryDismissTop() is { } handled)
        {
            return handled;
        }

        if (_session.CurrentStack is { } current && _session.Back.TryHandlePageBack(current))
        {
            return NavigationResult.Completed;
        }

        return await DispatchAsync(async host =>
        {
            if (_session.TryDismissTop() is { } dismissal)
            {
                return dismissal;
            }

            if (_session.CurrentStack is not { } section)
            {
                return NavigationResult.NoHistory;
            }

            if (_session.Back.TryHandlePageBack(section))
            {
                return NavigationResult.Completed;
            }

            var modal = section.ModalStack.LastOrDefault();
            if (modal is null && section.StackDepth <= 1)
            {
                if (_session.Region is { } region)
                {
                    return await region.BackAtRootAsync(cancellationToken);
                }

                return section is ShellSection selected
                    ? await Sections.ReturnToPreviousSectionAsync(host, selected, cancellationToken)
                    : NavigationResult.NoHistory;
            }

            var attachment = _session.AttachmentToken;
            using var guardCancellation = PageLeaveGuard.ObserveCancellation(_session.Pages,
                modal ?? section.CurrentPage, cancellationToken, attachment, checkBeforePop: true);
            var removed = modal is null ? await PopPageAsync(section) : await section.PopModalAsync();
            if (removed is not null)
            {
                return NavigationResult.Completed;
            }

            cancellationToken.ThrowIfCancellationRequested();
            return attachment.IsCancellationRequested ? NavigationResult.HostUnavailable : NavigationResult.Rejected;
        }, cancellationToken, changesSection: true).ConfigureAwait(false);
    }

    internal Task<Page?> PopPageAsync(NavigationPage section) =>
        _session.Pages.GetOptions(section.CurrentPage)?.Transitions is { } transitions
            ? section.PopAsync(transitions.Back)
            : section.PopAsync();

    public Task<NavigationResult> ResetSectionAsync(ShellSectionId section,
        CancellationToken cancellationToken = default) =>
        DispatchAsync(async host =>
        {
            if (!SectionNavigation.TryFindSection(host, section, out _, out var target) || target is null)
            {
                return NavigationResult.UnknownSection;
            }

            return await Sections.ResetSectionAsync(host, target, cancellationToken);
        }, cancellationToken);

    internal Exception? Publish(ShellSectionId? section, ShellPageInstanceId? pageId, object? content, bool canGoBack)
    {
        Exception? firstFailure = null;
        var forward = _session.History?.CanGoForward == true && _session.CurrentStack?.ModalStack.Count == 0;
        if (_current.Section != section || _current.CanGoBack != canGoBack || _current.CanGoForward != forward ||
            _current.CurrentPageId != pageId || !ReferenceEquals(_current.CurrentContent, content))
        {
            var snapshot = new NavigationSnapshot(section, content, canGoBack)
            {
                CurrentPageId = pageId,
                CanGoForward = forward
            };
            Volatile.Write(ref _current, snapshot);
            if (_publishing)
            {
                return null;
            }

            // A handler may publish again. Finish the current delivery before sending
            // the latest state. NavigationEvents preserves individual operations.
            _publishing = true;
            try
            {
                do
                {
                    snapshot = _current;
                    foreach (var handler in Delegate.EnumerateInvocationList(Changed))
                    {
                        try
                        {
                            handler(_session.Navigation, snapshot);
                        }
                        catch (Exception error)
                        {
                            firstFailure ??= error;
                            ObserverDelivery.Report(error);
                        }
                    }
                } while (!ReferenceEquals(snapshot, _current));
            }
            finally
            {
                _publishing = false;
            }
        }

        return firstFailure;
    }

    internal Task<NavigationResult> DispatchAsync(Func<AppShell, Task<NavigationResult>> operation,
        CancellationToken cancellationToken, bool changesSection = false)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<NavigationResult>(cancellationToken);
        }

        if (!WindowWait.TryBegin(_session, out var wait))
        {
            return Task.FromResult(_session.Reject(NavigationResult.Rejected));
        }

        var operationTask =
            DispatchCoreAsync(operation, cancellationToken, changesSection, wait?.AcrossWindows == true);
        return wait is null ? operationTask : wait.UntilAsync(operationTask);
    }

    private async Task<NavigationResult> DispatchCoreAsync(Func<AppShell, Task<NavigationResult>> operation,
        CancellationToken cancellationToken, bool changesSection, bool acrossWindows)
    {
        var callback = new NavigationCallback(_session, operation, cancellationToken);
        var admission = await _session.Queue.EnterAsync(_gate, cancellationToken, callback.Lifetime,
            changesSection ? _pendingOpenings : null, acrossWindows).ConfigureAwait(false);
        if (admission != NavigationResult.Completed)
        {
            return _session.Reject(admission);
        }

        try
        {
            // Await dispatch and the native transition separately to avoid an extra Unwrap task.
            var transition = await Dispatcher.UIThread.InvokeAsync<Task<NavigationResult>>(callback.InvokeAsync)
                .GetTask().ConfigureAwait(false);
            return await transition.ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
            if (Current.CanGoForward && _session.Navigation.HasForwardCommand)
            {
                await Dispatcher.UIThread.InvokeAsync(_session.Navigation.RefreshForwardCommand);
            }
        }
    }
}
