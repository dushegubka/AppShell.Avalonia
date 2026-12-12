namespace AppShell.Avalonia.Navigation;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;

using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Overlays;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Threading;

/// <summary>Exposes navigation for one shell to view models and composition roots.</summary>
public sealed partial class AppShellSession : IAsyncDisposable
{
    private const string AlreadyHosted = "This AppShellSession is already attached to another shell.";
    private const string MissingPageServices =
        "Register the session with AddAppShellSession() or configure PageScopeFactory or PageServices.";
    private const string UnregisteredPage = "The session's page services did not provide a page of type '{0}'.";
    private const string MissingReuseKey = "Page reuse requires a key with a non-null value.";
    private const string MissingDataScope = "Opening a generated page with input requires a page scope factory.";
    private const string ReuseWithResult = "A page opened with a result context must have its own navigation entry.";
    private readonly TaskNavigation _navigation;
    private readonly PageLifetimes _pageLifetimes = new();
    private readonly CancellationTokenSource _windowLifetime = new();
    private AppShell? _host;
    private WeakReference<AppShell>? _owner;
    private TopLevel? _topLevel;
    private CancellationTokenSource? _attachment;
    private Task _pendingPageCreation = Task.CompletedTask;
    private bool _disposed;
    private ShellSection? _observedSection;

    public AppShellSession() : this(TimeProvider.System)
    {
    }

    public AppShellSession(TimeProvider timeProvider)
    {
        _navigation = new TaskNavigation(this);
        Overlays = new OverlayServices(this, timeProvider);
        Overlays.Changed += Publish;
    }

    internal CancellationToken AttachmentToken => _attachment?.Token ?? default;

    public IAppShellNavigation Navigation => _navigation;
    public IAppShellStackNavigation StackNavigation => _navigation;
    public IAppShellPageResults PageResults => _navigation;
    internal OverlayServices Overlays { get; }
    internal AppShell? AttachedShell => _host;
    public IDialogService Dialogs => Overlays;
    public IModalService Modals => Overlays;
    public IBottomSheetService BottomSheets => Overlays;
    public IToastService Toasts => Overlays;
    public IPopupService Popups => Overlays;

    /// <summary>Provides registered pages when <see cref="PageScopeFactory"/> is absent.</summary>
    public IServiceProvider? PageServices { get; init; }

    /// <summary>Creates a DI scope owned by each registered page opened through this session.</summary>
    public IServiceScopeFactory? PageScopeFactory { get; init; }

    /// <summary>Opens a registered page in the active section.</summary>
    /// <exception cref="InvalidOperationException">Page services are unavailable or the page type is unregistered.</exception>
    public Task<NavigationResult> PushAsync<TPage>(CancellationToken cancellationToken = default)
        where TPage : Page => PushRegisteredPageAsync(typeof(TPage), cancellationToken);

    [OverloadResolutionPriority(-1)]
    public Task<NavigationResult> PushAsync<TPage>(ShellPageOptions options, CancellationToken cancellationToken = default)
        where TPage : Page => PushRegisteredPageAsync(typeof(TPage), cancellationToken, options: options);

    internal Task<NavigationResult> PushRegisteredPageAsync(Type pageType, CancellationToken cancellationToken,
        IAppShellViewModelNavigation? windowNavigation = null, ShellPageOptions? options = null, object? data = null) =>
        _navigation.PushRegisteredPageAsync(CreateRegisteredPageRequest(pageType, windowNavigation, options, data),
            cancellationToken);

    internal Task<(NavigationResult Status, Task<ShellPageResult<TResult>> Completion)>
        OpenRegisteredForResultAsync<TInput, TResult>(Type pageType, TInput input,
            IAppShellViewModelNavigation windowNavigation, ShellPageOptions? options, CancellationToken cancellationToken) =>
        _navigation.OpenRegisteredForResultAsync<TInput, TResult>(input,
            context => CreateRegisteredPageRequest(pageType, windowNavigation, options, context), cancellationToken);

    private ShellPageRequest CreateRegisteredPageRequest(Type pageType, IAppShellViewModelNavigation? windowNavigation,
        ShellPageOptions? options, object? data) =>
        CreatePageServiceRequest(services =>
        {
            if (services.GetService(pageType) is not Page page || !pageType.IsInstanceOfType(page))
            {
                throw new InvalidOperationException(string.Format(UnregisteredPage, pageType));
            }

            return page;
        }, windowNavigation, options, data);

    internal Task<NavigationResult> PushScopedMappedPageAsync(Func<IServiceProvider, Page> createPage,
        IAppShellViewModelNavigation windowNavigation, CancellationToken cancellationToken, ShellPageOptions? options) =>
        _navigation.PushMappedPageAsync(CreatePageServiceRequest(createPage, windowNavigation, options), cancellationToken);

    private ShellPageRequest CreatePageServiceRequest(Func<IServiceProvider, Page> createPage,
        IAppShellViewModelNavigation? windowNavigation, ShellPageOptions? options, object? data = null) =>
        new(token =>
        {
            token.ThrowIfCancellationRequested();
            var scope = PageScopeFactory?.CreateAsyncScope();
            try
            {
                if (data is not null && scope is null)
                {
                    throw new InvalidOperationException(MissingDataScope);
                }

                var services = scope is { } pageScope
                    ? pageScope.ServiceProvider
                    : PageServices ?? throw new InvalidOperationException(MissingPageServices);
                if (data is not null || scope is not null && (windowNavigation is not null || options?.Group is not null))
                {
                    var context = data is null
                        ? services.GetService<AppShellPageNavigationContext>()
                        : services.GetRequiredService<AppShellPageNavigationContext>();
                    if (context is not null)
                    {
                        context.Navigation = windowNavigation;
                        context.Data = data;
                        context.Group = options?.Group;
                    }
                }

                return ValueTask.FromResult(new ShellPageContent(createPage(services), Lifetime: scope));
            }
            catch
            {
                _pageLifetimes.Discard(scope);
                throw;
            }
        }) { Options = options };

    internal Task<NavigationResult> PushMappedPageAsync(ShellPageRequest request, CancellationToken cancellationToken) =>
        _navigation.PushMappedPageAsync(request, cancellationToken);

    /// <summary>Sets the time on screen for text toasts in this session without an explicit duration.</summary>
    public TimeSpan DefaultToastDuration
    {
        get => Overlays.DefaultToastDuration;
        init => Overlays.DefaultToastDuration = value;
    }

    internal bool HasSectionGuard(ShellSection? section) =>
        ActivePageOf(section) is { } page &&
        (AppShell.GetCanLeaveCommand(page) is not null || _pageLifetimes.FindGuard(page) is not null);

    internal Task<NavigationResult> SelectItemAsync(object item, bool reselect = false) =>
        _navigation.SelectItemAsync(item, reselect);

    private Func<NavigatingFromEventArgs, Task>? FindSectionGuard(ShellSection? section)
    {
        var current = ActivePageOf(section);
        return current is null ? null : _pageLifetimes.FindGuard(current);
    }

    private static Page? ActivePageOf(ShellSection? section) =>
        section?.ModalStack.LastOrDefault() ?? section?.NavigationStack.LastOrDefault();

    private static bool IsPageOwned(AppShell host, Page page) =>
        page.Parent is not null || page.Navigation is not null || host.NavigationItems.Any(item =>
            item.Section.NavigationStack.Contains(page) || item.Section.ModalStack.Contains(page));

    public event EventHandler<Exception>? PageCleanupFailed
    {
        add => _pageLifetimes.CleanupFailed += value;
        remove => _pageLifetimes.CleanupFailed -= value;
    }

    /// <summary>Waits for the page resources already queued for release.</summary>
    public Task WhenPagesReleasedAsync() => _pageLifetimes.WhenReleasedAsync();

    internal void Attach(AppShell host)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_owner is { } owner && (!owner.TryGetTarget(out var existing) || !ReferenceEquals(existing, host)))
        {
            throw new InvalidOperationException(AlreadyHosted);
        }

        if (_host is null)
        {
            _host = host;
            Overlays.RefreshDismissal();
            _owner ??= new WeakReference<AppShell>(host);
            _attachment = new CancellationTokenSource();
        }

        var topLevel = TopLevel.GetTopLevel(host);
        if (!ReferenceEquals(_topLevel, topLevel))
        {
            StopObservingTopLevel();
            _topLevel = topLevel;
            if (topLevel is not null)
            {
                topLevel.Closed += OnTopLevelClosed;
            }
        }
    }

    internal void Detach(AppShell host)
    {
        if (ReferenceEquals(_host, host))
        {
            _host = null;
            Overlays.RefreshDismissal();
            var attachment = _attachment;
            _attachment = null;
            CancelOpeningRoots();
            CancelAndDispose(attachment);
            UpdateSelection();
        }
    }

    public async ValueTask DisposeAsync()
    {
        Task[] openingRoots = [];
        try
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                openingRoots = _rootCreations.Select(root => root.Finished.Task).ToArray();
                Close();
            }).GetTask().ConfigureAwait(false);
        }
        finally
        {
            await Volatile.Read(ref _pendingPageCreation).ConfigureAwait(false);
            await Task.WhenAll(openingRoots).ConfigureAwait(false);
            await WhenPagesReleasedAsync().ConfigureAwait(false);
            await Overlays.WhenRegisteredOverlaysReleasedAsync().ConfigureAwait(false);
        }
    }

    private void OnTopLevelClosed(object? sender, EventArgs args) => Close();

    private void Close()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _navigation.ClearPreviousSections();
        StopObservingTopLevel();
        try
        {
            Overlays.Close();
        }
        finally
        {
            try
            {
                if (_host is { } host)
                {
                    Detach(host);
                }
            }
            finally
            {
                try
                {
                    CancelAndDispose(_windowLifetime);
                }
                finally
                {
                    try
                    {
                        _pageLifetimes.ReleaseAll();
                    }
                    finally
                    {
                        ReconcileLoadedRoots(null);
                    }
                }
            }
        }
    }

    private void StopObservingTopLevel()
    {
        if (_topLevel is { } topLevel)
        {
            _topLevel = null;
            topLevel.Closed -= OnTopLevelClosed;
        }
    }

    private void CancelAndDispose(CancellationTokenSource? source)
    {
        if (source is null)
        {
            return;
        }

        try
        {
            source.Cancel();
        }
        catch (AggregateException exception)
        {
            _pageLifetimes.ReportFailure(exception);
        }
        finally
        {
            source.Dispose();
        }
    }

    internal void UpdateSelection()
    {
        if (_host is { } currentHost)
        {
            ReconcileLoadedRoots(currentHost);
            _navigation.ReconcilePreviousSections(currentHost.NavigationItems);
            _pageLifetimes.Reconcile(currentHost.NavigationItems);
            ReconcileOpeningRoots(currentHost);
        }

        var section = _host?.SelectedSection;
        var sectionChanged = !ReferenceEquals(section, _observedSection);
        if (sectionChanged)
        {
            if (_observedSection is { } previous)
            {
                previous.PropertyChanged -= OnSectionPropertyChanged;
                previous.Pushed -= OnStackChanged;
                previous.Popped -= OnStackChanged;
                previous.PoppedToRoot -= OnStackChanged;
                previous.PageInserted -= OnStackChanged;
                previous.PageRemoved -= OnStackChanged;
                previous.ModalPushed -= OnStackChanged;
                previous.ModalPopped -= OnStackChanged;
            }

            _observedSection = section;
            if (section is not null)
            {
                section.PropertyChanged += OnSectionPropertyChanged;
                section.Pushed += OnStackChanged;
                section.Popped += OnStackChanged;
                section.PoppedToRoot += OnStackChanged;
                section.PageInserted += OnStackChanged;
                section.PageRemoved += OnStackChanged;
                section.ModalPushed += OnStackChanged;
                section.ModalPopped += OnStackChanged;
            }
        }

        Publish();
        if (sectionChanged && section is not null)
        {
            _ = EnsureSectionRootAsync(section);
        }
    }

    internal void OnSectionAvailabilityChanged()
    {
        if (_navigation.HasPreviousSections)
        {
            Publish();
        }
    }

    private void OnStackChanged(object? sender, EventArgs args) => Publish();

    private void OnSectionPropertyChanged(object? sender, global::Avalonia.AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is not ShellSection section || !ReferenceEquals(section, _observedSection))
        {
            return;
        }

        if (args.Property == NavigationPage.ContentProperty || args.Property == ShellSection.IdProperty ||
            args.Property == NavigationPage.IsNavigatingProperty && !section.IsNavigating)
        {
            Publish();
        }
        else if (args.Property == ShellSection.RootPageRequestProperty && _host is { } host)
        {
            ReconcileOpeningRoots(host);
            _ = EnsureSectionRootAsync(section);
        }
    }

    private void Publish()
    {
        var section = _observedSection;
        var page = section?.ModalStack.LastOrDefault() ?? section?.NavigationStack.LastOrDefault();
        ObserveBackHandler(page);
        var content = page is ContentPage contentPage ? contentPage.Content : page;
        _navigation.Publish(new NavigationSnapshot(
            section?.Id is { } id ? new ShellSectionId(id) : null, content,
            Overlays.CanDismissTop || _backHandler?.CanExecute(null) == true || section is not null &&
            (section.ModalStack.Count > 0 || section.NavigationStack.Count > 1 ||
                _host is { } host && _navigation.CanReturnToPreviousSection(host, section))));
    }

    private sealed partial class TaskNavigation : IAppShellStackNavigation, IAppShellPageResults
    {
        private readonly AppShellSession _session;
        private readonly SemaphoreSlim _gate = new(1, 1);
        private NavigationSnapshot _current = new(null, null, false);

        public TaskNavigation(AppShellSession session)
        {
            _session = session;
        }

        internal ShellSection? ExplicitPopSection { get; private set; }
        public NavigationSnapshot Current => Volatile.Read(ref _current);
        public bool CanGoBack => Current.CanGoBack;
        public event EventHandler<NavigationSnapshot>? Changed;

        public Task<NavigationResult> SelectSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default) =>
            DispatchAsync(async host =>
            {
                if (!TryFindSection(host, section, out var index, out _) || host.ItemsView[index] is not { } item)
                {
                    return NavigationResult.UnknownSection;
                }

                return await SelectItemAsync(host, item, cancellationToken);
            }, cancellationToken);

        internal Task<NavigationResult> SelectItemAsync(object item, bool reselect) =>
            DispatchAsync(host => SelectItemAsync(host, item, CancellationToken.None, reselect), CancellationToken.None);

        private async Task<NavigationResult> SelectItemAsync(AppShell host, object item, CancellationToken cancellationToken,
            bool reselect = false)
        {
            if (host.IndexOfSectionItem(item) < 0 || host.ResolveSection(item) is not { } target)
            {
                return NavigationResult.UnknownSection;
            }

            var attachment = _session._attachment!;
            if (ReferenceEquals(host.SelectedSection, target))
            {
                var ready = await WaitForSelectedRootAsync(host, target, attachment, cancellationToken);
                return ready == NavigationResult.Completed && reselect && ReferenceEquals(host.SelectedSection, target) &&
                    TabbedPage.GetIsTabEnabled(target)
                    ? await ReselectAsync(host, target, cancellationToken)
                    : ready;
            }

            if (!TabbedPage.GetIsTabEnabled(target))
            {
                return NavigationResult.Rejected;
            }

            var origin = host.SelectedSection;
            var originPage = ActivePageOf(origin);
            if (originPage is not null && PageLeaveGuard.IsWaiting(originPage))
            {
                return NavigationResult.Rejected;
            }

            var attachmentToken = attachment.Token;
            if (_session.FindSectionGuard(origin) is { } guard)
            {
                var args = new NavigatingFromEventArgs(target.NavigationStack.LastOrDefault(), NavigationType.Replace);
                await guard(args);
                if (args.Cancel)
                {
                    return NavigationResult.Rejected;
                }
            }

            var status = CheckSelection();
            if (status != NavigationResult.Completed)
            {
                return status;
            }

            if (originPage is not null && AppShell.GetCanLeaveCommand(originPage) is not null)
            {
                using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(attachmentToken, cancellationToken);
                var allowed = await PageLeaveGuard.CanLeaveAsync(originPage, lifetime.Token);
                status = CheckSelection();
                if (status != NavigationResult.Completed)
                {
                    return status;
                }

                if (!allowed)
                {
                    return NavigationResult.Rejected;
                }
            }

            host.CommitSelection(item);
            return ReferenceEquals(host.SelectedSection, target)
                ? await WaitForSelectedRootAsync(host, target, attachment, cancellationToken)
                : NavigationResult.Rejected;

            NavigationResult CheckSelection()
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!ReferenceEquals(_session._host, host) || !ReferenceEquals(_session._attachment, attachment))
                {
                    return NavigationResult.HostUnavailable;
                }

                return ReferenceEquals(host.SelectedSection, origin) && ReferenceEquals(ActivePageOf(origin), originPage) &&
                    host.IndexOfSectionItem(item) >= 0 && TabbedPage.GetIsTabEnabled(target)
                    ? NavigationResult.Completed
                    : NavigationResult.Rejected;
            }
        }

        private async Task<NavigationResult> WaitForSelectedRootAsync(AppShell host, ShellSection section,
            CancellationTokenSource attachment, CancellationToken cancellationToken)
        {
            var result = await _session.EnsureSectionRootAsync(section).WaitAsync(cancellationToken);
            if (!ReferenceEquals(_session._host, host) || !ReferenceEquals(_session._attachment, attachment))
            {
                return NavigationResult.HostUnavailable;
            }

            return result == NavigationResult.Completed && !ReferenceEquals(host.SelectedSection, section)
                ? NavigationResult.Rejected
                : result;
        }

        private async Task<NavigationResult> ReselectAsync(AppShell host, ShellSection section,
            CancellationToken cancellationToken)
        {
            if (section.ResetOnReselect && (section.ModalStack.Count > 0 || section.CanGoBack))
            {
                return await ResetSectionAsync(host, section, cancellationToken);
            }

            var parameter = section.ReselectCommandParameter;
            if (section.ReselectCommand is { } command && command.CanExecute(parameter))
            {
                command.Execute(parameter);
            }

            return NavigationResult.Completed;
        }

        public async Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(TInput input,
            Func<ShellPageContext<TInput, TResult>, ShellPageContent> contentFactory,
            CancellationToken openingCancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(contentFactory);
            var opening = await OpenPageForResultAsync<TInput, TResult>(input,
                context => new ShellPageRequest(_ => ValueTask.FromResult(contentFactory(context))),
                PageSource.Request, openingCancellationToken).ConfigureAwait(false);
            return await opening.Completion.ConfigureAwait(false);
        }

        internal Task<(NavigationResult Status, Task<ShellPageResult<TResult>> Completion)>
            OpenRegisteredForResultAsync<TInput, TResult>(TInput input,
                Func<ShellPageContext<TInput, TResult>, ShellPageRequest> createRequest, CancellationToken cancellationToken) =>
            OpenPageForResultAsync(input, createRequest, PageSource.Di, cancellationToken);

        private async Task<(NavigationResult Status, Task<ShellPageResult<TResult>> Completion)>
            OpenPageForResultAsync<TInput, TResult>(TInput input,
                Func<ShellPageContext<TInput, TResult>, ShellPageRequest> createRequest, PageSource source,
                CancellationToken openingCancellationToken)
        {
            var completion = new TaskCompletionSource<ShellPageResult<TResult>>(TaskCreationOptions.RunContinuationsAsynchronously);
            ShellSection? owner = null;
            Page? page = null;
            var closing = false;

            var context = new ShellPageContext<TInput, TResult>(input, CloseAsync);
            var request = createRequest(context);
            if (request.Options is { Reuse: not ShellPageReuse.AlwaysPush })
            {
                throw new ArgumentException(ReuseWithResult, nameof(ShellPageRequest.Options));
            }

            var opened = await OpenPageAsync(request, openingCancellationToken, BindPage, source: source).ConfigureAwait(false);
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

                    if (_session._disposed)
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
                DispatchAsync(async host =>
                {
                    if (owner is not { } section || page is not { } target ||
                        !ReferenceEquals(host.SelectedSection, section) ||
                        !ReferenceEquals(section.CurrentPage, target) || section.ModalStack.Count > 0)
                    {
                        return NavigationResult.Rejected;
                    }

                    var attachment = _session._attachment;
                    target.Navigating += CancelIfUnavailable;
                    closing = true;
                    try
                    {
                        if (!ReferenceEquals(await PopPageAsync(section), target))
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
                        if (!ReferenceEquals(_session._attachment, attachment) ||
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

        public async Task<ShellPageScope?> GetCurrentPageAsync(CancellationToken cancellationToken = default) =>
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return _session._host?.SelectedSection is { } section && ActivePageOf(section) is { } page
                    ? _session._pageLifetimes.GetScope(section, page, _session.Overlays)
                    : null;
            });

        public Task<NavigationResult> PopToAsync(ShellPageScope target, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(target);
            return DispatchAsync(async host =>
            {
                if (host.SelectedSection is not { } section || target.Page is not { } page ||
                    !_session._pageLifetimes.Owns(target, page) || !section.NavigationStack.Contains(page))
                {
                    return NavigationResult.UnknownPage;
                }

                return await PopToPageAsync(host, section, page, cancellationToken, target);
            }, cancellationToken);
        }

        private async Task<NavigationResult> PopToPageAsync(AppShell host, ShellSection section, Page page,
            CancellationToken cancellationToken, ShellPageScope? target = null)
        {
            if (section.ModalStack.Count > 0)
            {
                return NavigationResult.Rejected;
            }

            var attachment = _session._attachment!.Token;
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
                if (_session._pageLifetimes.GetOptions(origin)?.Transitions is { } transitions)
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
                    !ReferenceEquals(section, host.SelectedSection) || !ReferenceEquals(origin, section.CurrentPage) ||
                    section.ModalStack.Count > 0 || target is not null && !ReferenceEquals(page, target.Page) ||
                    !section.NavigationStack.Contains(page))
                {
                    args.Cancel = true;
                }

                return Task.CompletedTask;
            }
        }

        public Task<NavigationResult> PushAsync(ShellPageRequest page, CancellationToken cancellationToken = default) =>
            OpenPageAsync(page, cancellationToken);

        public Task<NavigationResult> ReplaceAsync(ShellPageRequest page, CancellationToken cancellationToken = default) =>
            OpenPageAsync(page, cancellationToken, replace: true);

        internal Task<NavigationResult> PushRegisteredPageAsync(ShellPageRequest page, CancellationToken cancellationToken) =>
            OpenPageAsync(page, cancellationToken, source: PageSource.Di);

        internal Task<NavigationResult> PushMappedPageAsync(ShellPageRequest page, CancellationToken cancellationToken) =>
            OpenPageAsync(page, cancellationToken, source: PageSource.MappingFactory);

        private enum PageSource
        {
            Request,
            Di,
            MappingFactory
        }

        private Task<NavigationResult> OpenPageAsync(ShellPageRequest page, CancellationToken cancellationToken,
            Func<ShellSection, Page, Action>? bindPage = null, bool replace = false, PageSource source = PageSource.Request)
        {
            ArgumentNullException.ThrowIfNull(page);
            var options = page.Options;
            if (options is { Reuse: not ShellPageReuse.AlwaysPush } && options.Key?.Value is null)
            {
                throw new ArgumentException(MissingReuseKey, nameof(page));
            }

            return DispatchAsync(async host =>
            {
                using var reservation = options?.Group?.Reserve(_session);
                if (reservation is { Accepted: false })
                {
                    return NavigationResult.Rejected;
                }

                ShellSection? requestedSection = null;
                var previousSection = options?.Section is not null ? host.SelectedSection : null;
                if (options?.Section is { } sectionId)
                {
                    if (!TryFindSection(host, sectionId, out var index, out requestedSection) ||
                        host.ItemsView[index] is not { } item)
                    {
                        return NavigationResult.UnknownSection;
                    }

                    var selection = await SelectItemAsync(host, item, cancellationToken);
                    if (selection != NavigationResult.Completed)
                    {
                        return selection;
                    }
                }

                if (host.SelectedSection is not { } section)
                {
                    return NavigationResult.UnknownSection;
                }

                if (requestedSection is not null && !ReferenceEquals(section, requestedSection))
                {
                    return NavigationResult.Rejected;
                }

                var currentAttachment = _session._attachment!;
                var ready = requestedSection is null
                    ? await WaitForSelectedRootAsync(host, section, currentAttachment, cancellationToken)
                    : NavigationResult.Completed;
                if (ready != NavigationResult.Completed)
                {
                    return ready;
                }

                bool ResultNeedsRoot() => (bindPage is not null || replace) && section.NavigationStack.Count == 0;

                NavigationResult FinishOpening(NavigationResult result = NavigationResult.Completed)
                {
                    if (result == NavigationResult.Completed && previousSection is { } from &&
                        !ReferenceEquals(from, section) && !_session._disposed &&
                        (_session._host is null || ReferenceEquals(host, _session._host)))
                    {
                        UpdatePreviousSection(host, section, from, options?.ReturnToPreviousSectionOnBack == true);
                    }

                    return result;
                }

                if (ResultNeedsRoot())
                {
                    return NavigationResult.NoHistory;
                }

                if (replace && section.ModalStack.Count > 0)
                {
                    return NavigationResult.Rejected;
                }

                if (bindPage is null && !replace && options is { Key: { } key, Reuse: not ShellPageReuse.AlwaysPush })
                {
                    if (section.ModalStack.Count == 0 &&
                        _session._pageLifetimes.GetOptions(section.CurrentPage) is { } currentOptions &&
                        currentOptions.Key == key && ReferenceEquals(currentOptions.Group, options.Group))
                    {
                        return FinishOpening();
                    }

                    if (options.Reuse == ShellPageReuse.PopToExisting)
                    {
                        for (var index = section.NavigationStack.Count - 1; index >= 0; index--)
                        {
                            var existing = section.NavigationStack[index];
                            if (_session._pageLifetimes.GetOptions(existing) is { } existingOptions &&
                                existingOptions.Key == key && ReferenceEquals(existingOptions.Group, options.Group))
                            {
                                return FinishOpening(await PopToPageAsync(host, section, existing, cancellationToken));
                            }
                        }
                    }
                }

                var group = options?.Group;
                if (group is not null && !group.TryJoin(_session))
                {
                    return NavigationResult.Rejected;
                }

                var attachment = currentAttachment.Token;
                var windowLifetime = _session._windowLifetime.Token;
                using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(attachment, cancellationToken);
                ShellPageContent? content = null;
                Page? target = null;
                var tracked = false;
                Page? origin = null;
                var pendingCreation = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                Volatile.Write(ref _session._pendingPageCreation, pendingCreation.Task);

                bool HasCommittedResultPage() =>
                    bindPage is not null && target is not null && section.NavigationStack.Contains(target);

                Task CancelIfDetached(NavigatingFromEventArgs args)
                {
                    if (lifetime.IsCancellationRequested || !ReferenceEquals(host.SelectedSection, section) ||
                        (tracked && !_session._pageLifetimes.IsTracked(target!)) || ResultNeedsRoot() ||
                        content?.Content is Page suppliedPage && !section.NavigationStack.Contains(suppliedPage) &&
                            IsPageOwned(host, suppliedPage))
                    {
                        args.Cancel = true;
                    }

                    return Task.CompletedTask;
                }

                try
                {
                    content = await page.CreateAsync(lifetime.Token);
                    if (source == PageSource.MappingFactory && content.Content is Page createdPage)
                    {
                        if (IsPageOwned(host, createdPage))
                        {
                            return NavigationResult.Rejected;
                        }

                        if (PageLifetimes.GetFactoryPageLifetime(createdPage, content.Lifetime) is { } pageLifetime)
                        {
                            content = content with { Lifetime = pageLifetime };
                        }
                    }

                    if (attachment.IsCancellationRequested)
                    {
                        return NavigationResult.HostUnavailable;
                    }

                    cancellationToken.ThrowIfCancellationRequested();
                    if (!ReferenceEquals(section, host.SelectedSection))
                    {
                        return NavigationResult.Rejected;
                    }

                    if (ResultNeedsRoot())
                    {
                        return NavigationResult.NoHistory;
                    }

                    ArgumentNullException.ThrowIfNull(content);
                    ArgumentNullException.ThrowIfNull(content.Content);
                    target = content.Content as Page ??
                        new ContentPage { Content = content.Content, Header = content.Title };
                    if (!section.NavigationStack.Contains(target))
                    {
                        if (content.Content is Page suppliedPage && IsPageOwned(host, suppliedPage))
                        {
                            return NavigationResult.Rejected;
                        }

                        var onRemoved = bindPage?.Invoke(section, target);
                        tracked = _session._pageLifetimes.Track(section, target, content, windowLifetime, onRemoved,
                            removeOnSectionRemoval: group is not null || source != PageSource.Request && content.Lifetime is not null,
                            options: options);
                    }
                    else if (bindPage is not null || replace || group is not null)
                    {
                        return NavigationResult.Rejected;
                    }
                    else if (source == PageSource.Di)
                    {
                        return ReferenceEquals(ActivePageOf(section), target)
                            ? FinishOpening()
                            : NavigationResult.Rejected;
                    }

                    pendingCreation.TrySetResult();
                    origin = section.CurrentPage;
                    if (origin is not null)
                    {
                        origin.Navigating += CancelIfDetached;
                    }

                    using var guardCancellation = PageLeaveGuard.ObserveCancellation(origin, lifetime.Token);
                    if (replace)
                    {
                        if (section.ModalStack.Count > 0)
                        {
                            return NavigationResult.Rejected;
                        }

                        if (options?.Transitions is { } replacementTransitions)
                        {
                            await section.ReplaceAsync(target, replacementTransitions.Forward);
                        }
                        else
                        {
                            await section.ReplaceAsync(target);
                        }
                    }
                    else if (options?.Transitions is { } pushTransitions)
                    {
                        await section.PushAsync(target, pushTransitions.Forward);
                    }
                    else
                    {
                        await section.PushAsync(target);
                    }
                    // The native stack is updated before its transition finishes. Keep an already-open result page on reattach.
                    if (attachment.IsCancellationRequested && !HasCommittedResultPage())
                    {
                        return NavigationResult.HostUnavailable;
                    }

                    if (!section.NavigationStack.Contains(target))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        return NavigationResult.Rejected;
                    }

                    return FinishOpening();
                }
                catch (OperationCanceledException) when (attachment.IsCancellationRequested)
                {
                    return HasCommittedResultPage() ? FinishOpening() : NavigationResult.HostUnavailable;
                }
                finally
                {
                    try
                    {
                        if (origin is not null)
                        {
                            origin.Navigating -= CancelIfDetached;
                        }

                        if (!tracked)
                        {
                            _session._pageLifetimes.Discard(content?.Lifetime);
                            _session._pageLifetimes.Discard(group?.Leave());
                        }
                        else if (target is not null && !section.NavigationStack.Contains(target))
                        {
                            _session._pageLifetimes.Release(target);
                        }
                        else
                        {
                            group?.MarkOpened();
                        }
                    }
                    finally
                    {
                        pendingCreation.TrySetResult();
                    }
                }
            }, cancellationToken);
        }

        public async Task<NavigationResult> GoBackAsync(CancellationToken cancellationToken = default)
        {
            bool HandleCurrent()
            {
                cancellationToken.ThrowIfCancellationRequested();
                return _session.Overlays.TryDismissTop() ||
                    _session._host?.SelectedSection is { } current && _session.TryHandlePageBack(current);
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

                if (host.SelectedSection is not { } section)
                {
                    return NavigationResult.NoHistory;
                }

                if (_session.TryHandlePageBack(section))
                {
                    return NavigationResult.Completed;
                }

                var modal = section.ModalStack.LastOrDefault();
                if (modal is null && !section.CanGoBack)
                {
                    return await ReturnToPreviousSectionAsync(host, section, cancellationToken);
                }

                using var guardCancellation = PageLeaveGuard.ObserveCancellation(modal ?? section.CurrentPage, cancellationToken);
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
            }, cancellationToken).ConfigureAwait(false);
        }

        private Task<Page?> PopPageAsync(ShellSection section) =>
            _session._pageLifetimes.GetOptions(section.CurrentPage)?.Transitions is { } transitions
                ? section.PopAsync(transitions.Back)
                : section.PopAsync();

        public Task<NavigationResult> ResetSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default) =>
            DispatchAsync(async host =>
            {
                if (!TryFindSection(host, section, out _, out var target) || target is null)
                {
                    return NavigationResult.UnknownSection;
                }

                return await ResetSectionAsync(host, target, cancellationToken);
            }, cancellationToken);

        private async Task<NavigationResult> ResetSectionAsync(AppShell host, ShellSection target,
            CancellationToken cancellationToken)
        {
            var attachment = _session._attachment!;
            var attachmentToken = attachment.Token;
            while (target.ModalStack.Count > 0)
            {
                using var modalCancellation = PageLeaveGuard.ObserveCancellation(target.ModalStack.LastOrDefault(),
                    cancellationToken, attachmentToken);
                if (await target.PopModalAsync() is null)
                {
                    if (modalCancellation is not null)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if (attachmentToken.IsCancellationRequested)
                        {
                            return NavigationResult.HostUnavailable;
                        }
                    }

                    return NavigationResult.Rejected;
                }

                cancellationToken.ThrowIfCancellationRequested();
                if (!ReferenceEquals(_session._attachment, attachment))
                {
                    return NavigationResult.HostUnavailable;
                }

                if (!host.NavigationItems.Any(item => ReferenceEquals(item.Section, target)))
                {
                    return NavigationResult.UnknownSection;
                }
            }

            using var guardCancellation = PageLeaveGuard.ObserveCancellation(target.CurrentPage, cancellationToken, attachmentToken);
            if (_session._pageLifetimes.GetOptions(target.CurrentPage)?.Transitions is { } transitions)
            {
                await target.PopToRootAsync(transitions.Back);
            }
            else
            {
                await target.PopToRootAsync();
            }
            if (target.ModalStack.Count == 0 && target.NavigationStack.Count <= 1)
            {
                return NavigationResult.Completed;
            }

            if (guardCancellation is not null)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (attachmentToken.IsCancellationRequested)
                {
                    return NavigationResult.HostUnavailable;
                }
            }

            return NavigationResult.Rejected;
        }

        internal void Publish(NavigationSnapshot snapshot)
        {
            if (_current.Section != snapshot.Section || _current.CanGoBack != snapshot.CanGoBack ||
                !ReferenceEquals(_current.CurrentContent, snapshot.CurrentContent))
            {
                Volatile.Write(ref _current, snapshot);
                Changed?.Invoke(this, snapshot);
            }
        }

        private async Task<NavigationResult> DispatchAsync(Func<AppShell, Task<NavigationResult>> operation, CancellationToken cancellationToken)
        {
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                return await Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (_session._host is not { } host)
                    {
                        return NavigationResult.HostUnavailable;
                    }

                    var result = await operation(host);
                    _session.UpdateSelection();
                    return result;
                }).ConfigureAwait(false);
            }
            finally
            {
                _gate.Release();
            }
        }

        private static bool TryFindSection(AppShell host, ShellSectionId id, out int index, out ShellSection? section)
        {
            index = -1;
            section = null;
            if (string.IsNullOrEmpty(id.Value))
            {
                return false;
            }

            var position = 0;
            foreach (var item in host.ItemsView)
            {
                if (host.ResolveSection(item) is { } candidate &&
                    string.Equals(candidate.Id, id.Value, StringComparison.Ordinal))
                {
                    if (section is not null)
                    {
                        return false;
                    }

                    index = position;
                    section = candidate;
                }

                position++;
            }

            return section is not null;
        }
    }
}
