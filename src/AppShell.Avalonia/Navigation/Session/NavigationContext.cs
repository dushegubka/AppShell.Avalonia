namespace AppShell.Avalonia.Navigation.Session;

using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Regions;
using global::Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Lifecycle.Execution;
using global::AppShell.Avalonia.Lifecycle.Hosting;
using global::AppShell.Avalonia.Navigation.Back;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Events.Delivery;
using global::AppShell.Avalonia.Navigation.Lifetimes;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Toasts;

/// <summary>Owns a single stack and its resources. Only the window context handles section changes.</summary>
internal sealed class NavigationContext : IAsyncDisposable
{
    private const string AlreadyHosted = "This NavigationContext is already attached to another shell.";
    private readonly Lock _configurationLock = new();
    private ShellDeepLinks? _links;
    private bool _linksConfigured;
    private NavigationEventSource? _events;
    private DestinationCatalog? _destinations;
    private FormPresentations? _forms;
    internal ForwardHistory? History => _stacks?.History;
    internal State.PageMemory? Memory { get; private set; }

    internal State.RememberedPage? DescribePage(State.IReplayTarget target, object? input, object? model) =>
        target.Persistence is not null || History is not null
            ? new State.RememberedPage(new State.PageReplay(target, input),
                target.Persistence?.Model is null ? null : model)
            : null;

    internal void RememberPage(Page page, ShellPageContent content, PageOptions? options, bool root)
    {
        if (content.Registration is not null || root || Memory is not null)
        {
            (Memory ??= new State.PageMemory()).Remember(page, content.Registration, options, root);
        }
    }

    internal void ClearForward(NavigationPage section) => _stacks?.ClearForward(section);

    private State.RestorationCatalog? _restoration;
    internal State.RestorationCatalog Restoration => LazyInitializer.EnsureInitialized(ref _restoration);

    internal void RegisterRestorable(State.IReplayTarget target, Func<object?, ShellPageKey>? keySelector)
    {
        lock (_configurationLock)
        {
            ObjectDisposedException.ThrowIf(IsDisposed, typeof(AppShellSession));
            Restoration.Register(target, keySelector);
        }
    }

    internal ModalPresentation DefaultModalPresentation
    {
        get;
        set
        {
            ModalRequest.Validate(value);
            field = value;
        }
    } = ModalPresentation.Dialog;

    internal FormPresentations Forms => LazyInitializer.EnsureInitialized(ref _forms);

    internal ShellDeepLinks GetLinks()
    {
        lock (_configurationLock)
        {
            var existing = _links;
            var links = _links ??= new ShellDeepLinks(Navigation);
            if (IsDisposed)
            {
                links.Close();
                return links;
            }

            if (_linksConfigured || (!Navigation.IsWindow && Region is null))
            {
                return links;
            }

            // A configuration callback can close the session before the router is returned.
            _linksConfigured = true;
            try
            {
                if (existing is null)
                {
                    AppShellServiceCollectionExtensions.ConfigureLinks(this, links);
                }
                else
                {
                    links.ExtendBeforeAttachment(this);
                }
            }
            catch
            {
                _linksConfigured = false;
                if (existing is null)
                {
                    links.Close();
                    _links = null;
                }

                throw;
            }

            return links;
        }
    }

    internal void OnRegionAttached()
    {
        lock (_configurationLock)
        {
            if (_links is not null && !_linksConfigured)
            {
                GetLinks();
            }
        }
    }

    internal NavigationQueue Queue { get; } = new();
    internal ShellNavigation Navigator { get; }
    internal PageLifetimes Pages { get; }
    private readonly SessionLifetime _lifetime;
    internal CancellationToken WindowToken => _lifetime.Token;
    internal AppShell? AttachedShell { get; private set; }
    private WeakReference<AppShell>? _owner;
    private LifecycleHost? _lifecycle;
    private IReadOnlyList<ShellNavigationItem>? _reconciledItems;
    internal volatile NavigationAttachment? Attachment;
    internal bool IsDisposed => _lifetime.IsClosed;
    private ActiveStackObserver? _stacks;
    internal NavigationPage? ObservedSection => _stacks?.Current;
    internal NavigationPage? CurrentStack => Region is null ? AttachedShell?.SelectedSection : Region.Host;
    internal RegionNode? Region { get; set; }
    internal NavigationContext WindowSession => Region is { } node ? node.Parent.Session.WindowSession : this;
    internal IServiceProvider? RegistrationServices { get; set; }
    private volatile RegionCollection? _regions;
    internal RegionCollection? Regions => _regions;

    internal RegionCollection GetRegions()
    {
        // DI can resolve the window navigator concurrently with the first visual attachment.
        // The collection subscribes to page releases and must be constructed exactly once.
        lock (_configurationLock)
        {
            if (_regions is null)
            {
                _regions = new RegionCollection(this);
            }

            return _regions;
        }
    }

    private SectionRoots? _roots;
    internal SectionRoots Roots => _roots ??= new SectionRoots(this);
    internal PageBackHandler Back { get; }

    internal bool HasPendingCreation => _lifetime.HasPendingCreation;

    // The parent release queue still waits for a removed region after its visual link is gone.
    internal NavigationContext? ReleasingParent { get; set; }

    internal bool IsWithin(CancellationToken owner, bool releasingOnly = false)
    {
        if (!releasingOnly && WindowToken == owner)
        {
            return true;
        }

        var stack = this;
        while (true)
        {
            var releasing = stack.ReleasingParent;
            var parent = releasing ?? stack.Region?.Parent.Session;
            if (parent is null)
            {
                return false;
            }

            // An attached child can still belong to an ancestor queued for release.
            if (parent.WindowToken == owner)
            {
                return !releasingOnly || releasing is not null;
            }

            stack = parent;
        }
    }

    internal void TrackPendingCreation(Task task) => _lifetime.TrackCreation(task);

    internal NavigationContext(TimeProvider timeProvider, NavigationRegion? owner = null)
    {
        _lifetime = new SessionLifetime(this);
        Pages = new PageLifetimes(this);
        Navigation = owner ?? new NavigationRegion(this);
        Navigator = new ShellNavigation(this);
        Back = new PageBackHandler(this);
        Overlays = new OverlayServices(this, timeProvider);
        Overlays.Changed += Publish;
    }

    internal CancellationToken AttachmentToken => Attachment?.Token ?? default;

    internal NavigationRegion Navigation { get; }

    /// <summary>Observes this window only. Subscriptions are released when the session closes.</summary>
    public INavigationEvents NavigationEvents
    {
        get
        {
            if (Volatile.Read(ref _events) is { } existing)
            {
                return existing;
            }

            var source = new NavigationEventSource(this);
            return Interlocked.CompareExchange(ref _events, source, null) ?? source;
        }
    }

    internal NavigationEventSource? EventSource => _events;

    internal DestinationCatalog Destinations => _destinations ??= new DestinationCatalog(this);

    internal NavigationTracker? EventTracker => _events?.Tracker;

    internal NavigationResult Reject(NavigationResult result)
    {
        if (EventTracker is { ObservesRejections: true } tracker)
        {
            if (Dispatcher.UIThread.CheckAccess())
            {
                tracker.Reject(ObservedSection, result);
            }
            else if (result == NavigationResult.QueueFull)
            {
                tracker.PostOverflow();
            }
            else
            {
                PostRejection(tracker, result);
            }
        }

        return result;
    }

    private void PostRejection(NavigationTracker tracker, NavigationResult result) =>
        Dispatcher.UIThread.Post(() => tracker.Reject(ObservedSection, result));

    internal OverlayServices Overlays { get; }

    internal bool CanDismissTop => Overlays.CanDismissTop ||
                                   Region is null && AttachedShell?.CanDismissDrawer == true;

    internal NavigationResult? TryDismissTop()
    {
        if (Overlays.TryDismissTop())
        {
            return NavigationResult.Completed;
        }

        return Region is null ? AttachedShell?.DismissTopDrawer() : null;
    }

    public IDialogService Dialogs => Overlays;

    public IModalService Modals => Overlays;

    public IBottomSheetService BottomSheets => Overlays;

    public IToastService Toasts => Overlays;

    public IPopupService Popups => Overlays;

    /// <summary>Provides registered pages when <see cref="PageScopeFactory"/> is absent.</summary>
    internal IServiceProvider? PageServices { get; set; }

    /// <summary>Creates a DI scope owned by each registered page opened through this session.</summary>
    internal IServiceScopeFactory? PageScopeFactory { get; set; }

    /// <summary>Sets the time on screen for text toasts in this session without an explicit duration.</summary>
    public TimeSpan DefaultToastDuration
    {
        get => Overlays.DefaultToastDuration;
        set => Overlays.DefaultToastDuration = value;
    }

    internal bool HasSectionGuard(NavigationPage? section) =>
        ActivePageOf(section) is { } page &&
        (AppShell.GetCanLeaveCommand(page) is not null || Pages.FindGuard(page) is not null);

    internal Task<NavigationResult> SelectItemAsync(object item, bool reselect = false) =>
        Navigator.SelectItemAsync(item, reselect);

    internal static Page? ActivePageOf(NavigationPage? section) =>
        section?.ModalStack.LastOrDefault() ?? section?.StackTop;

    public event EventHandler<Exception>? PageCleanupFailed
    {
        add => Pages.CleanupFailed += value;
        remove => Pages.CleanupFailed -= value;
    }

    /// <summary>Waits for the page resources already queued for release.</summary>
    public Task WhenPagesReleasedAsync()
    {
        var pending = Pages.WhenReleasedAsync();
        if (!pending.IsCompleted && (PageRelease.WaitsFor(WindowToken, releasingOnly: true) ||
                                     LifecycleExecution.IsDrainingIn(WindowToken) ||
                                     EventRun.IsDrainingIn(WindowToken) ||
                                     NavigationCallback.IsCreatingFor(WindowToken, releasingOnly: true)))
        {
            throw new InvalidOperationException(RecursivePageRelease);
        }

        return pending;
    }

    internal void Attach(AppShell host)
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        if (Overlays.Host is { } overlays)
        {
            OverlayServices.VerifyWindow(overlays, host);
        }

        if (_owner is { } owner && (!owner.TryGetTarget(out var existing) || !ReferenceEquals(existing, host)))
        {
            throw new InvalidOperationException(AlreadyHosted);
        }

        if (AttachedShell is null)
        {
            AttachedShell = host;
            Overlays.RefreshDismissal();
            _owner ??= new WeakReference<AppShell>(host);
            Attachment = new NavigationAttachment();
        }

        _lifetime.Observe(TopLevel.GetTopLevel(host));
    }

    internal void TransferTo(NavigationContext replacement)
    {
        _stacks?.ClearHistories();
        Memory = null;
        _roots?.ReconcileLoadedRoots(null);
        Pages.RemoveSessionPages();
        _regions?.TransferTo(replacement);
        if (_lifecycle is { } lifecycle)
        {
            _lifecycle = null;
            lifecycle.TransferTo(replacement);
            replacement._lifecycle = lifecycle;
        }

        Pages.ReleaseAll();
    }

    internal void ChangeWindow(NavigationContext previous)
    {
        if (Attachment is { } old)
        {
            Attachment = new NavigationAttachment();
            _lifetime.CancelAndDispose(old.Source);
        }

        _stacks?.ClearHistories();
        Memory = null;
        _stacks?.UpdateHistory();
        _lifecycle?.ChangeWindow(WindowSession.WindowToken);
        Pages.RemoveSessionPages();
        Navigation.ResetMappings();
        if (previous.RegistrationServices != WindowSession.RegistrationServices ||
            previous.PageScopeFactory != WindowSession.PageScopeFactory ||
            previous.PageServices != WindowSession.PageServices)
        {
            lock (_configurationLock)
            {
                _links = null;
                _linksConfigured = false;
            }
        }

        _regions?.ChangeWindow(previous);
        if (Navigator.Current.CanGoForward)
        {
            Publish();
        }
    }

    internal void Detach(AppShell host)
    {
        if (ReferenceEquals(AttachedShell, host))
        {
            AttachedShell = null;
            _reconciledItems = null;
            Overlays.RefreshDismissal();
            var attachment = Attachment;
            Attachment = null;
            _roots?.CancelOpeningRoots();
            _lifetime.CancelAndDispose(attachment?.Source);
            UpdateSelection();

            // A replacement session already owns the same active page during a session swap.
            if (Region is null && AttachedShell is null &&
                (host.AttachedSession is null || ReferenceEquals(host.AttachedSession, this)))
            {
                host.ObserveNavigationVisibility(null);
            }
        }
    }

    internal void VerifyCanDispose() => _lifetime.VerifyCanDispose();

    public ValueTask DisposeAsync() => _lifetime.DisposeAsync();

    internal ValueTask DisposeFromOwnerAsync() => _lifetime.DisposeFromOwnerAsync();

    private const string RecursivePageRelease =
        "This callback is part of the pending page cleanup and cannot wait for its own completion.";

    internal Task[] PendingRootCreations() => _roots?.PendingCreations() ?? [];

    internal void ClearRegistrations()
    {
        lock (_configurationLock)
        {
            _restoration = null;
            _links?.Close();
        }

        Navigation.ResetMappings();
    }

    internal void CloseHost()
    {
        _stacks?.ClearHistories();
        Memory = null;
        _events?.Close();
        _lifecycle?.Dispose();
        _lifecycle = null;
        Navigator.ClearPreviousSections();
        try
        {
            Overlays.Close();
        }
        finally
        {
            if (AttachedShell is { } host)
            {
                Detach(host);
            }
        }
    }

    internal void ReleasePages()
    {
        try
        {
            if (_owner is not null && _owner.TryGetTarget(out var shell) && shell.AttachedSession == this)
            {
                Pages.RemoveSessionPages();
            }

            Pages.ReleaseAll();
        }
        finally
        {
            _roots?.ReconcileLoadedRoots(null);
        }
    }

    internal void UpdateSelection()
    {
        if (Region is null && AttachedShell is { } currentHost)
        {
            // AppShell publishes a new immutable list only when the section collection is rebuilt.
            var items = currentHost.NavigationItems;
            if (!ReferenceEquals(items, _reconciledItems))
            {
                _roots?.ReconcileLoadedRoots(currentHost);
                Navigator.Sections.ReconcilePreviousSections(currentHost.NavigationItems);
                _lifecycle?.ReconcileSections(currentHost.NavigationItems);
                _stacks?.ForgetInactive(items);
                Pages.Reconcile(currentHost.NavigationItems);

                // A release callback can reinsert a section before its page options have been saved.
                // Invalidate even a nested pass in that case, so the next selection restores those options.
                _reconciledItems = ReferenceEquals(AttachedShell, currentHost) &&
                                   ReferenceEquals(currentHost.NavigationItems, items)
                    ? items
                    : null;
            }

            // The request can change on an inactive section even when membership is stable.
            _roots?.ReconcileOpeningRoots(currentHost);
        }

        StackObserver.UpdateSelection();
    }

    private ActiveStackObserver StackObserver => _stacks ??= new ActiveStackObserver(this);

    internal void OnSectionAvailabilityChanged()
    {
        if (Region is null && (Navigator.Sections.HasPreviousSections ||
                               AttachedShell?.SelectedSection?.BackTarget is not null))
        {
            Publish();
        }
    }

    internal void TransferRegionStack(NavigationPage previous, NavigationPage next)
    {
        RegionStackTransfer.Move(Pages, previous, next, _stacks);
        _lifecycle?.TransferStack(previous, next);
    }

    internal void RefreshLifecycle() => RefreshLifecycle(ActivePageOf(ObservedSection));

    internal void RefreshLifecycle(Page? current)
    {
        var section = ObservedSection;
        if (IsDisposed)
        {
            return;
        }

        if (_lifecycle is null && section is not null &&
            (AppShell.GetLifecycle(section) is not null ||
             current is not null && AppShell.GetLifecycle(current) is not null))
        {
            _lifecycle = new LifecycleHost(this);
        }

        _lifecycle?.Refresh();
    }

    internal Page? PendingRoot { get; set; }

    internal void Publish() => Publish(duringCleanup: IsDisposed);

    internal void Publish(bool duringCleanup) => StackObserver.Publish(duringCleanup);
}
