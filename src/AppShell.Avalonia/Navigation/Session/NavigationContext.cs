namespace AppShell.Avalonia.Navigation.Session;

using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Regions;
using global::Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Lifecycle.Hosting;
using global::AppShell.Avalonia.Navigation.Back;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Events.Delivery;
using global::AppShell.Avalonia.Navigation.Lifetimes;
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

    internal ShellDeepLinks GetLinks()
    {
        lock (_configurationLock)
        {
            var links = _links ?? new ShellDeepLinks(Navigation);
            if (!_linksConfigured && (Navigation.IsWindow || Region is not null))
            {
                if (_links is null)
                {
                    AppShellServiceCollectionExtensions.ConfigureLinks(this, links);
                }
                else
                {
                    links.ExtendBeforeAttachment(this);
                }

                _linksConfigured = true;
            }

            return _links = links;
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

    internal ShellNavigation Navigator { get; }
    internal PageLifetimes Pages { get; } = new();
    private readonly CancellationTokenSource _windowLifetime = new();
    internal CancellationToken WindowToken => _windowLifetime.Token;
    internal AppShell? AttachedShell { get; private set; }
    private WeakReference<AppShell>? _owner;
    private TopLevel? _topLevel;
    private LifecycleHost? _lifecycle;
    internal CancellationTokenSource? Attachment { get; private set; }
    private Task _pendingPageCreation = Task.CompletedTask;
    internal bool IsDisposed { get; private set; }
    internal NavigationPage? ObservedSection { get; private set; }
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

    internal void TrackPendingCreation(Task task) => Volatile.Write(ref _pendingPageCreation, task);

    internal NavigationContext(TimeProvider timeProvider, NavigationRegion? owner = null)
    {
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

    internal NavigationTracker? EventTracker => _events?.Tracker;

    internal NavigationResult Reject(NavigationResult result)
    {
        if (EventTracker is { ObservesRejections: true } tracker)
        {
            if (Dispatcher.UIThread.CheckAccess())
            {
                tracker.Reject(ObservedSection, result);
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

    internal Func<NavigatingFromEventArgs, Task>? FindSectionGuard(ShellSection? section)
    {
        var current = ActivePageOf(section);
        return current is null ? null : Pages.FindGuard(current);
    }

    internal static Page? ActivePageOf(NavigationPage? section) =>
        section?.ModalStack.LastOrDefault() ?? section?.NavigationStack.LastOrDefault();

    internal static bool IsPageOwned(AppShell host, Page page) =>
        page.Parent is not null || page.Navigation is not null || host.NavigationItems.Any(item =>
            item.Section.NavigationStack.Contains(page) || item.Section.ModalStack.Contains(page));

    public event EventHandler<Exception>? PageCleanupFailed
    {
        add => Pages.CleanupFailed += value;
        remove => Pages.CleanupFailed -= value;
    }

    /// <summary>Waits for the page resources already queued for release.</summary>
    public Task WhenPagesReleasedAsync()
    {
        var pending = Pages.WhenReleasedAsync();
        if (!pending.IsCompleted && EventRun.IsRemovingOwner && _events?.IsExecutingHandler() == true)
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
            Attachment = new CancellationTokenSource();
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

    internal void TransferLifecycleTo(NavigationContext replacement)
    {
        // The shell can be reattached after a session change outside the visual tree.
        if (!ReferenceEquals(replacement, this) && _lifecycle is { } lifecycle)
        {
            _lifecycle = null;
            lifecycle.TransferTo(replacement);
            replacement._lifecycle = lifecycle;
        }
    }

    internal void Detach(AppShell host)
    {
        if (ReferenceEquals(AttachedShell, host))
        {
            AttachedShell = null;
            Overlays.RefreshDismissal();
            var attachment = Attachment;
            Attachment = null;
            _roots?.CancelOpeningRoots();
            CancelAndDispose(attachment);
            UpdateSelection();

            // A replacement session already owns the same active page during a session swap.
            if (Region is null && AttachedShell is null &&
                (host.AttachedSession is null || ReferenceEquals(host.AttachedSession, this)))
            {
                host.ObserveNavigationVisibility(null);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_events?.IsExecutingHandler() == true)
        {
            throw new InvalidOperationException(RecursiveEventDisposal);
        }

        Task[] openingRoots = [];
        try
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                openingRoots = _roots?.PendingCreations() ?? [];
                Close();
            }).GetTask().ConfigureAwait(false);
        }
        finally
        {
            await Volatile.Read(ref _pendingPageCreation).ConfigureAwait(false);
            await Task.WhenAll(openingRoots).ConfigureAwait(false);
            await WhenPagesReleasedAsync().ConfigureAwait(false);
            if (_events is { } events)
            {
                await events.WhenDrainedAsync().ConfigureAwait(false);
            }

            await Overlays.WhenRegisteredOverlaysReleasedAsync().ConfigureAwait(false);
        }
    }

    private const string RecursiveEventDisposal =
        "Dispose the session outside its event handler. Session shutdown waits for that handler.";

    private const string RecursivePageRelease =
        "Page cleanup waits for this handler. Wait for page release outside the removed owner's subscription.";

    private void OnTopLevelClosed(object? sender, EventArgs args) => Close();

    private void Close()
    {
        if (IsDisposed)
        {
            return;
        }

        IsDisposed = true;
        _events?.Close();
        _lifecycle?.Dispose();
        _lifecycle = null;
        Navigator.ClearPreviousSections();
        StopObservingTopLevel();
        try
        {
            Overlays.Close();
        }
        finally
        {
            try
            {
                if (AttachedShell is { } host)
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
                        Pages.ReleaseAll();
                    }
                    finally
                    {
                        _roots?.ReconcileLoadedRoots(null);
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
            Pages.ReportFailure(exception);
        }
        finally
        {
            source.Dispose();
        }
    }

    internal void UpdateSelection()
    {
        if (Region is null && AttachedShell is { } currentHost)
        {
            Roots.ReconcileLoadedRoots(currentHost);
            Navigator.Sections.ReconcilePreviousSections(currentHost.NavigationItems);
            _lifecycle?.ReconcileSections(currentHost.NavigationItems);
            Pages.Reconcile(currentHost.NavigationItems);
            Roots.ReconcileOpeningRoots(currentHost);
        }

        var section = AttachedShell is null ? null : CurrentStack;
        EventTracker?.UpdateSections(AttachedShell);
        var oldSection = ObservedSection;
        var sectionChanged = !ReferenceEquals(section, ObservedSection);
        if (sectionChanged)
        {
            if (ObservedSection is { } previous)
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

            // Direct tab changes bypass the navigation queue, including tabs without an Id.
            if (Region is null && !Navigator.Sections.IsCommittingSelection)
            {
                Navigator.BeginSelection();
            }

            ObservedSection = section;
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
        if (sectionChanged && ReferenceEquals(section, ObservedSection))
        {
            EventTracker?.SelectionChanged(oldSection, section);
        }

        if (sectionChanged && section is ShellSection selected && Region is null)
        {
            _ = Roots.EnsureSectionRootAsync(selected);
        }
    }

    internal void OnSectionAvailabilityChanged()
    {
        if (Region is null && Navigator.Sections.HasPreviousSections)
        {
            Publish();
        }
    }

    private void OnStackChanged(object? sender, EventArgs args) => Publish();

    private void OnSectionPropertyChanged(object? sender, global::Avalonia.AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is not NavigationPage section || !ReferenceEquals(section, ObservedSection))
        {
            return;
        }

        if (args.Property == AppShell.LifecycleProperty)
        {
            RefreshLifecycle();
        }
        else if (args.Property == NavigationPage.ContentProperty || args.Property == ShellSection.IdProperty ||
                 args.Property == NavigationPage.IsNavigatingProperty && !section.IsNavigating)
        {
            Publish();
        }
        else if (args.Property == ShellSection.RootPageRequestProperty && section is ShellSection root &&
                 AttachedShell is { } host)
        {
            Roots.ReconcileOpeningRoots(host);
            _ = Roots.EnsureSectionRootAsync(root);
        }
    }

    internal void TransferRegionStack(NavigationPage previous, NavigationPage next)
    {
        RegionStackTransfer.Move(Pages, previous, next);
        _lifecycle?.TransferStack(previous, next);
    }

    internal void RefreshLifecycle() => RefreshLifecycle(ActivePageOf(ObservedSection));

    private void RefreshLifecycle(Page? current)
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

    internal void Publish()
    {
        var section = ObservedSection;
        // A replacement commits its new top before the native removal notifications.
        // Publish the final Back state once and leave individual events and lifetime tracking intact.
        if (PendingRoot is { } root && section is { StackDepth: > 1, ModalStack.Count: 0 } &&
            ReferenceEquals(section.Content, root))
        {
            return;
        }

        var page = section?.ModalStack.LastOrDefault() ?? section?.NavigationStack.LastOrDefault();
        Back.ObserveBackHandler(page);
        Regions?.Observe(page);
        if (Region is null)
        {
            AttachedShell?.ObserveNavigationVisibility(page);
        }

        var content = page is ContentPage contentPage ? contentPage.Content : page;
        Navigator.Publish(
            (section as ShellSection)?.Id is { } id ? new ShellSectionId(id) : null, content,
            Overlays.CanDismissTop || Back.CanHandle || Regions?.CanGoBack == true ||
            Region?.CanClearRoot == true || section is not null &&
            (section.ModalStack.Count > 0 || section.StackDepth > 1 ||
             section is ShellSection selected && AttachedShell is { } host &&
             Navigator.Sections.CanReturnToPreviousSection(host, selected)));
        RefreshLifecycle(page);
        Region?.Region.RefreshHistory();
    }
}
