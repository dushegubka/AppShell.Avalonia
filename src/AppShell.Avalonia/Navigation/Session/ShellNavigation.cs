namespace AppShell.Avalonia.Navigation.Session;

using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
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

    internal bool IsBlockedByCallback => _gate.CurrentCount == 0 && NavigationCallback.IsActive;

    private readonly SemaphoreSlim _gate = new(1, 1);

    private PendingPageOpenings? _pendingOpenings;

    internal PendingPageOpenings PendingOpenings => LazyInitializer.EnsureInitialized(ref _pendingOpenings);

    private NavigationSnapshot _current = new(null, null, false);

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
        _results.OpenPageForResultAsync(input, createRequest, PageSource.Request, token);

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
        _session.Regions is { } regions
            ? regions.GoBackAsync(cancellationToken)
            : GoBackInStackAsync(cancellationToken);

    internal async Task<NavigationResult> GoBackInStackAsync(CancellationToken cancellationToken)
    {
        bool HandleCurrent()
        {
            cancellationToken.ThrowIfCancellationRequested();
            return _session.Overlays.TryDismissTop() ||
                   _session.CurrentStack is { } current && _session.Back.TryHandlePageBack(current);
        }

        if (Dispatcher.UIThread.CheckAccess() ? HandleCurrent() : await Dispatcher.UIThread.InvokeAsync(HandleCurrent))
        {
            return NavigationResult.Completed;
        }

        return await DispatchAsync(async host =>
        {
            if (_session.Overlays.TryDismissTop())
            {
                return NavigationResult.Completed;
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

    internal Exception? Publish(ShellSectionId? section, object? content, bool canGoBack)
    {
        Exception? firstFailure = null;
        if (_current.Section != section || _current.CanGoBack != canGoBack ||
            !ReferenceEquals(_current.CurrentContent, content))
        {
            var snapshot = new NavigationSnapshot(section, content, canGoBack);
            Volatile.Write(ref _current, snapshot);
            // The navigation is committed. A failed observer must not turn it into a failed request.
            foreach (var handler in Delegate.EnumerateInvocationList(Changed))
            {
                try
                {
                    handler(this, snapshot);
                }
                catch (Exception error)
                {
                    firstFailure ??= error;
                    System.Diagnostics.Trace.TraceError(error.ToString());
                }
            }
        }

        return firstFailure;
    }

    internal async Task<NavigationResult> DispatchAsync(Func<AppShell, Task<NavigationResult>> operation,
        CancellationToken cancellationToken, bool changesSection = false)
    {
        var admission = await _session.Queue.EnterAsync(_gate, cancellationToken, _session.WindowToken,
            changesSection ? _pendingOpenings : null).ConfigureAwait(false);
        if (admission != NavigationResult.Completed)
        {
            return _session.Reject(admission);
        }

        try
        {
            return await Dispatcher.UIThread.InvokeAsync(async () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_session.AttachedShell is not { } host)
                {
                    return _session.Reject(NavigationResult.HostUnavailable);
                }

                if (_session.Region?.ParentNavigating == true)
                {
                    return _session.Reject(NavigationResult.Rejected);
                }

                if (_session.Regions is { } regions)
                {
                    regions.NavigationToken = cancellationToken;
                }

                // Native Navigating handlers are opaque. Carry reentry protection across every await.
                using var callback = new NavigationCallback();
                _session.EventTracker?.Begin(_session.CurrentStack);
                try
                {
                    var result = await operation(host);
                    _session.UpdateSelection();
                    _session.EventTracker?.Finish(result);
                    return result;
                }
                catch (Exception error)
                {
                    _session.EventTracker?.Finish(NavigationResult.Rejected, error);
                    throw;
                }
                finally
                {
                    if (_session.Regions is { } current)
                    {
                        current.NavigationToken = default;
                    }
                }
            }).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }
}
