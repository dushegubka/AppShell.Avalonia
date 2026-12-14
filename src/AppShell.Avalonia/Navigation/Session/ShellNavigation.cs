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

internal sealed class ShellNavigation : IAppShellStackNavigation, IAppShellPageResults
{
    private readonly AppShellSession _session;

    private readonly PageResults _results;
    internal SectionNavigation Sections { get; }

    private readonly SemaphoreSlim _gate = new(1, 1);

    private PendingPageOpenings? _pendingOpenings;

    internal PendingPageOpenings PendingOpenings => LazyInitializer.EnsureInitialized(ref _pendingOpenings);

    private NavigationSnapshot _current = new(null, null, false);

    public ShellNavigation(AppShellSession session)
    {
        _session = session;
        Sections = new SectionNavigation(session);
        _results = new PageResults(session);
    }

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
        Func<ShellPageContext<TInput, TResult>, ShellPageContent> contentFactory,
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
            Func<ShellPageContext<TInput, TResult>, ShellPageRequest> createRequest,
            CancellationToken cancellationToken) =>
        _results.OpenPageForResultAsync(input, createRequest, PageSource.Di, cancellationToken);

    internal Task<(NavigationResult Status, Task<ShellPageResult<TResult>> Completion)>
        OpenLocalResultAsync<TInput, TResult>(TInput input,
            Func<ShellPageContext<TInput, TResult>, ShellPageRequest> createRequest, CancellationToken token) =>
        _results.OpenPageForResultAsync(input, createRequest, PageSource.Request, token);

    public async Task<ShellPageScope?> GetCurrentPageAsync(CancellationToken cancellationToken = default) =>
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return _session.CurrentStack is { } section &&
                   AppShellSession.ActivePageOf(section) is { } page
                ? _session.Pages.GetScope(section, page, _session.Overlays)
                : null;
        });

    public Task<NavigationResult> PopToAsync(ShellPageScope target, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        return DispatchAsync(async host =>
        {
            if (_session.CurrentStack is not { } section || target.Page is not { } page ||
                !_session.Pages.Owns(target, page) || !section.NavigationStack.Contains(page))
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

        using var guardCancellation = PageLeaveGuard.ObserveCancellation(origin, cancellationToken, attachment);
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
                !section.NavigationStack.Contains(page))
            {
                args.Cancel = true;
            }

            return Task.CompletedTask;
        }
    }

    public Task<NavigationResult> PushAsync(ShellPageRequest page, CancellationToken cancellationToken = default) =>
        PageOpening.OpenAsync(_session, page, cancellationToken);

    public Task<NavigationResult> ReplaceAsync(ShellPageRequest page, CancellationToken cancellationToken = default) =>
        PageOpening.OpenAsync(_session, page, cancellationToken, operation: PageOperation.Replace);

    public Task<NavigationResult> ReplaceStackAsync(ShellPageRequest page, CancellationToken cancellationToken = default) =>
        PageOpening.OpenAsync(_session, page, cancellationToken, operation: PageOperation.ReplaceStack);

    internal Task<NavigationResult>
        PushRegisteredPageAsync(ShellPageRequest page, CancellationToken cancellationToken) =>
        PageOpening.OpenAsync(_session, page, cancellationToken, source: PageSource.Di);

    internal Task<NavigationResult> PushMappedPageAsync(ShellPageRequest page, CancellationToken cancellationToken) =>
        PageOpening.OpenAsync(_session, page, cancellationToken, source: PageSource.MappingFactory);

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

            using var guardCancellation =
                PageLeaveGuard.ObserveCancellation(modal ?? section.CurrentPage, cancellationToken);
            var removed = modal is null ? await PopPageAsync(section) : await section.PopModalAsync();
            if (removed is not null)
            {
                return NavigationResult.Completed;
            }

            if (guardCancellation is not null)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            return NavigationResult.Rejected;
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

    internal void Publish(NavigationSnapshot snapshot)
    {
        if (_current.Section != snapshot.Section || _current.CanGoBack != snapshot.CanGoBack ||
            !ReferenceEquals(_current.CurrentContent, snapshot.CurrentContent))
        {
            Volatile.Write(ref _current, snapshot);
            Changed?.Invoke(this, snapshot);
        }
    }

    internal async Task<NavigationResult> DispatchAsync(Func<AppShell, Task<NavigationResult>> operation,
        CancellationToken cancellationToken, bool changesSection = false)
    {
        if (changesSection && !cancellationToken.IsCancellationRequested)
        {
            BeginSelection();
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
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
