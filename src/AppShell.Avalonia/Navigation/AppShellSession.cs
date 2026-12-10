namespace AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Overlays;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Threading;

/// <summary>Exposes navigation for one shell to view models and composition roots.</summary>
public sealed class AppShellSession : IAsyncDisposable
{
    private const string AlreadyHosted = "This AppShellSession is already attached to another shell.";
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
        Overlays = new OverlayServices(timeProvider);
        Overlays.Changed += Publish;
    }

    internal CancellationToken AttachmentToken => _attachment?.Token ?? default;

    public IAppShellNavigation Navigation => _navigation;
    public IAppShellPageResults PageResults => _navigation;
    internal OverlayServices Overlays { get; }
    public IDialogService Dialogs => Overlays;
    public IModalService Modals => Overlays;
    public IBottomSheetService BottomSheets => Overlays;
    public IToastService Toasts => Overlays;
    public IPopupService Popups => Overlays;

    /// <summary>Sets the time on screen for text toasts in this session without an explicit duration.</summary>
    public TimeSpan DefaultToastDuration
    {
        get => Overlays.DefaultToastDuration;
        init => Overlays.DefaultToastDuration = value;
    }

    internal bool HasSectionGuard(ShellSection? section) =>
        ActivePageOf(section) is { } page &&
        (AppShell.GetCanLeaveCommand(page) is not null || _pageLifetimes.FindGuard(page) is not null);

    internal Task<NavigationResult> SelectItemAsync(object item) => _navigation.SelectItemAsync(item);

    private Func<NavigatingFromEventArgs, Task>? FindSectionGuard(ShellSection? section)
    {
        var current = ActivePageOf(section);
        return current is null ? null : _pageLifetimes.FindGuard(current);
    }

    private static Page? ActivePageOf(ShellSection? section) =>
        section?.ModalStack.LastOrDefault() ?? section?.NavigationStack.LastOrDefault();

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
            var attachment = _attachment;
            _attachment = null;
            CancelAndDispose(attachment);
            UpdateSelection();
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await Dispatcher.UIThread.InvokeAsync(Close).GetTask().ConfigureAwait(false);
        }
        finally
        {
            await Volatile.Read(ref _pendingPageCreation).ConfigureAwait(false);
            await WhenPagesReleasedAsync().ConfigureAwait(false);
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
                    _pageLifetimes.ReleaseAll();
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
            _pageLifetimes.Reconcile(currentHost.NavigationItems);
        }

        var section = _host?.SelectedSection;
        if (!ReferenceEquals(section, _observedSection))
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
    }

    private void OnStackChanged(object? sender, EventArgs args) => Publish();

    private void OnSectionPropertyChanged(object? sender, global::Avalonia.AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == NavigationPage.ContentProperty || args.Property == ShellSection.IdProperty)
        {
            Publish();
        }
    }

    private void Publish()
    {
        var section = _observedSection;
        var page = section?.ModalStack.LastOrDefault() ?? section?.NavigationStack.LastOrDefault();
        var content = page is ContentPage contentPage ? contentPage.Content : page;
        _navigation.Publish(new NavigationSnapshot(
            section?.Id is { } id ? new ShellSectionId(id) : null, content,
            Overlays.CanDismissTop ||
            section is not null && (section.ModalStack.Count > 0 || section.NavigationStack.Count > 1)));
    }

    private sealed class TaskNavigation : IAppShellNavigation, IAppShellPageResults
    {
        private readonly AppShellSession _session;
        private readonly SemaphoreSlim _gate = new(1, 1);
        private NavigationSnapshot _current = new(null, null, false);

        public TaskNavigation(AppShellSession session)
        {
            _session = session;
        }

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

        internal Task<NavigationResult> SelectItemAsync(object item) =>
            DispatchAsync(host => SelectItemAsync(host, item, CancellationToken.None), CancellationToken.None);

        private async Task<NavigationResult> SelectItemAsync(AppShell host, object item, CancellationToken cancellationToken)
        {
            if (host.IndexOfSectionItem(item) < 0 || host.ResolveSection(item) is not { } target)
            {
                return NavigationResult.UnknownSection;
            }

            if (ReferenceEquals(host.SelectedSection, target))
            {
                return NavigationResult.Completed;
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

            var attachment = _session._attachment!;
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
            return ReferenceEquals(host.SelectedSection, target) ? NavigationResult.Completed : NavigationResult.Rejected;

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

        public async Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(TInput input,
            Func<ShellPageContext<TInput, TResult>, ShellPageContent> contentFactory,
            CancellationToken openingCancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(contentFactory);

            var completion = new TaskCompletionSource<ShellPageResult<TResult>>(TaskCreationOptions.RunContinuationsAsynchronously);
            ShellSection? owner = null;
            Page? page = null;
            var closing = false;

            var context = new ShellPageContext<TInput, TResult>(input, CloseAsync);
            var request = new ShellPageRequest(_ => ValueTask.FromResult(contentFactory(context)));
            var opened = await PushPageAsync(request, openingCancellationToken, BindPage).ConfigureAwait(false);
            if (opened != NavigationResult.Completed)
            {
                return new ShellPageResult<TResult>.NotOpened(opened);
            }

            return await completion.Task.ConfigureAwait(false);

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
                        if (!ReferenceEquals(await section.PopAsync(), target))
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

        public Task<NavigationResult> PushAsync(ShellPageRequest page, CancellationToken cancellationToken = default) =>
            PushPageAsync(page, cancellationToken);

        private Task<NavigationResult> PushPageAsync(ShellPageRequest page, CancellationToken cancellationToken,
            Func<ShellSection, Page, Action>? bindPage = null)
        {
            ArgumentNullException.ThrowIfNull(page);
            return DispatchAsync(async host =>
            {
                if (host.SelectedSection is not { } section)
                {
                    return NavigationResult.UnknownSection;
                }

                bool ResultNeedsRoot() => bindPage is not null && section.NavigationStack.Count == 0;

                if (ResultNeedsRoot())
                {
                    return NavigationResult.NoHistory;
                }

                var attachment = _session._attachment!.Token;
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
                        (tracked && !_session._pageLifetimes.IsTracked(target!)) || ResultNeedsRoot())
                    {
                        args.Cancel = true;
                    }

                    return Task.CompletedTask;
                }

                try
                {
                    content = await page.CreateAsync(lifetime.Token);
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
                        var onRemoved = bindPage?.Invoke(section, target);
                        tracked = _session._pageLifetimes.Track(section, target, content, windowLifetime, onRemoved);
                    }
                    else if (bindPage is not null)
                    {
                        return NavigationResult.Rejected;
                    }

                    pendingCreation.TrySetResult();
                    origin = section.CurrentPage;
                    if (origin is not null)
                    {
                        origin.Navigating += CancelIfDetached;
                    }

                    using var guardCancellation = PageLeaveGuard.ObserveCancellation(origin, lifetime.Token);
                    await section.PushAsync(target);
                    // The native stack is updated before its transition finishes. Keep an already-open result page on reattach.
                    if (attachment.IsCancellationRequested && !HasCommittedResultPage())
                    {
                        return NavigationResult.HostUnavailable;
                    }

                    if (!section.NavigationStack.Contains(target))
                    {
                        if (guardCancellation is not null)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                        }

                        return NavigationResult.Rejected;
                    }

                    return NavigationResult.Completed;
                }
                catch (OperationCanceledException) when (attachment.IsCancellationRequested)
                {
                    return HasCommittedResultPage() ? NavigationResult.Completed : NavigationResult.HostUnavailable;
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
                        }
                        else if (target is not null && !section.NavigationStack.Contains(target))
                        {
                            _session._pageLifetimes.Release(target);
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
            if (await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return _session.Overlays.TryDismissTop();
                }))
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

                var modal = section.ModalStack.LastOrDefault();
                if (modal is null && !section.CanGoBack)
                {
                    return NavigationResult.NoHistory;
                }

                using var guardCancellation = PageLeaveGuard.ObserveCancellation(modal ?? section.CurrentPage, cancellationToken);
                var removed = modal is null ? await section.PopAsync() : await section.PopModalAsync();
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

        public Task<NavigationResult> ResetSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default) =>
            DispatchAsync(async host =>
            {
                if (!TryFindSection(host, section, out _, out var target) || target is null)
                {
                    return NavigationResult.UnknownSection;
                }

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
                await target.PopToRootAsync();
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
