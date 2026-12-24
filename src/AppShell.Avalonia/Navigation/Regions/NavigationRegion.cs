namespace AppShell.Avalonia.Navigation.Regions;

using Contracts;
using Session;
using System.Windows.Input;
using Controls.Commands;
using global::Avalonia.Controls;
using DeepLinks;
using Events;
using Lifetimes;
using Pages;
using Registration;
using Results;
using Sections;
using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::Avalonia.Threading;

/// <summary>A local navigator attached to one NavigationPage. The owning page controls the stack's lifetime.</summary>
/// <remarks>Local openings wait for attachment. Pass a cancellation token when a view may never appear.
/// Without the AppShell generator, import AppShell.Avalonia.Navigation.Contracts for the page extensions.
/// A replacement host must be empty and idle. Close native modal pages before moving a stack.</remarks>
public sealed class NavigationRegion : INavigator
{
    private volatile TaskCompletionSource<bool>? _attached;
    private volatile bool _stopping;
    private RegionPages? _pages;
    private NavigationForwardCommand? _forwardCommand;

    public NavigationRegion()
    {
        Session = new NavigationContext(TimeProvider.System, this);
        _attached = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    internal NavigationRegion(NavigationContext session)
    {
        Session = session;
    }

    internal NavigationContext Session { get; }
    internal void ResetMappings() => Volatile.Write(ref _pages, null);

    internal void InitializePageMappings(IReadOnlyDictionary<Type, AppShellPageMapping> mappings) =>
        Volatile.Read(ref _pages)?.InitializeMappings(mappings);

    internal bool Owns(AppShellPageMapping mapping) => Volatile.Read(ref _pages)?.Owns(mapping) == true;
    internal bool IsWindow => _attached is null;
    internal RegionPages Pages => _pages ?? LazyInitializer.EnsureInitialized(ref _pages, () => new RegionPages(this));

    /// <summary>Maximum requests waiting for this stack, excluding the current transition.
    /// The default is 64. Zero allows only immediate dispatch. Overflow returns NavigationResult.QueueFull.</summary>
    public int MaxPendingNavigations
    {
        get => Session.Queue.Limit;
        init => Session.Queue.Limit = value;
    }

    /// <summary>Visible time for text toasts without a duration from the call or the matching policy.
    /// When omitted, uses the current window's default duration.</summary>
    public TimeSpan DefaultToastDuration
    {
        get => Session.Overlays.DefaultToastDuration;
        init => Session.Overlays.DefaultToastDuration = value;
    }

    /// <summary>Stable key unique among regions of one owner page. Unnamed regions are not persisted.</summary>
    public string? RestorationKey
    {
        get;
        set
        {
            if (value is not null)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(value);
            }

            field = value;
        }
    }

    /// <summary>Maximum number of typed openings retained for this region. Disabled by default.</summary>
    public int ForwardLimit
    {
        get;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            field = value;
        }
    }

    public NavigationRegionId Id { get; } = new(Guid.NewGuid());

    public INavigator? Parent => Session.Region?.Parent;

    /// <summary>The owning window, or null when the region has no owner.</summary>
    public INavigator? Root => IsWindow ? this : Parent?.Root;

    public NavigationSnapshot Current => Session.Navigator.Current;
    public bool CanGoBack => Session.Navigator.CanGoBack;

    /// <summary>Whether this region has a Forward entry. Observe Changed for updates.</summary>
    public bool CanGoForward => Current.CanGoForward;

    /// <summary>Reopens the next page in this region's own history.</summary>
    public ICommand ForwardCommand => _forwardCommand ??= new NavigationForwardCommand(() => this);

    internal bool CanExecuteForward => !_stopping && !Session.IsDisposed && Session.AttachedShell is not null &&
                                       CanGoForward && !Session.Navigator.IsBusy &&
                                       Session.Region?.ParentNavigating != true &&
                                       Session.CurrentStack is { IsNavigating: false, ModalStack.Count: 0 };

    internal bool HasForwardCommand => Session.AttachedShell is { } host &&
                                       (Volatile.Read(ref _forwardCommand) is not null ||
                                        IsWindow && host.HasForwardCommand);

    internal void RefreshForwardCommand()
    {
        _forwardCommand?.Invalidate();
        if (IsWindow)
        {
            Session.AttachedShell?.RefreshForwardCommand();
        }
    }

    /// <inheritdoc />
    public Task<NavigationResult> GoForwardAsync(CancellationToken cancellationToken = default) =>
        Session.Navigator.GoForwardAsync(cancellationToken);

    public INavigationEvents NavigationEvents => Session.NavigationEvents;
    public ShellDeepLinks Links => Session.Configuration.GetLinks();
    IOverlayServices INavigator.Overlays => Session.Overlays;
    public IDialogService Dialogs => Session.Overlays;
    public IModalService Modals => Session.Overlays;
    public IBottomSheetService BottomSheets => Session.Overlays;
    public IPopupService Popups => Session.Overlays;
    public IToastService Toasts => Session.Overlays;

    public event EventHandler<NavigationSnapshot>? Changed
    {
        add => Session.Navigator.Changed += value;
        remove => Session.Navigator.Changed -= value;
    }

    public event EventHandler<Exception>? PageCleanupFailed
    {
        add => Session.PageCleanupFailed += value;
        remove => Session.PageCleanupFailed -= value;
    }

    /// <summary>Wait for page resources already queued for release in this stack.</summary>
    /// <exception cref="InvalidOperationException">The release queue is waiting for the calling operation
    /// or subscription to finish.</exception>
    public Task WhenPagesReleasedAsync() => Session.WhenPagesReleasedAsync();

    /// <summary>Give this visible region priority for Back without opening a page.</summary>
    public void Activate()
    {
        Dispatcher.UIThread.VerifyAccess();
        Session.Region?.Activate();
    }

    public Task<NavigationResult> SelectSectionAsync(ShellSectionId section,
        CancellationToken cancellationToken = default) =>
        Session.WindowSession.Navigator.SelectSectionAsync(section, cancellationToken);

    public Task<NavigationResult> ResetSectionAsync(ShellSectionId section,
        CancellationToken cancellationToken = default) =>
        Session.WindowSession.Navigator.ResetSectionAsync(section, cancellationToken);

    /// <inheritdoc cref="INavigator.GetCurrentPageScopeAsync"/>
    public Task<ShellPageScope?> GetCurrentPageScopeAsync(CancellationToken cancellationToken = default) =>
        Session.Navigator.GetCurrentPageScopeAsync(cancellationToken);

    public Task<NavigationResult> PopToAsync(ShellPageScope target, CancellationToken cancellationToken = default) =>
        Session.Navigator.PopToAsync(target, cancellationToken);

    public Task<NavigationResult> GoBackAsync(CancellationToken cancellationToken = default) =>
        Session.Navigator.GoBackAsync(cancellationToken);

    Task<NavigationResult> IPageNavigator.NavigateAsync(PageOperation operation, ShellPageRequest page,
        CancellationToken cancellationToken) => Open(page, operation, cancellationToken);

    Task<NavigationResult> IPageNavigator.NavigateAsync(PageOperation operation, ShellPageTarget target,
        PageOptions? options, CancellationToken cancellationToken) =>
        Pages.OpenTargetAsync(target, options, operation, cancellationToken);

    Task<NavigationResult> IPageNavigator.NavigateAsync<TInput>(PageOperation operation,
        ShellPageTarget<TInput> target, TInput input, PageOptions? options, CancellationToken cancellationToken) =>
        Pages.OpenAsync(target, input, options, operation, cancellationToken);

    public Task<NavigationResult> PushAsync<TPage>(PageOptions? options = null,
        CancellationToken cancellationToken = default)
        where TPage : Page => Pages.OpenPageAsync(typeof(TPage), options, cancellationToken);

    public Task<NavigationResult> PushViewModelAsync<TViewModel>(PageOptions? options = null,
        CancellationToken cancellationToken = default) where TViewModel : class =>
        Pages.OpenViewModelAsync(typeof(TViewModel), options, cancellationToken);

    public Task<NavigationResult> PushViewModelAsync(object viewModel, PageOptions? options = null,
        string? title = null, Func<CancellationToken, ValueTask<bool>>? canLeave = null,
        CancellationToken cancellationToken = default) =>
        Pages.OpenInstanceAsync(viewModel, options, title, canLeave, cancellationToken);

    /// <inheritdoc />
    public async Task<NavigationResult> PushAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target,
        TInput input, PageOptions? options = null, CancellationToken cancellationToken = default)
    {
        var opening = await Pages.OpenResultAsync(target, input, options, cancellationToken).ConfigureAwait(false);
        return opening.Status;
    }

    /// <inheritdoc />
    public async Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(
        ShellPageTarget<TInput, TResult> target,
        TInput input, PageOptions? options = null, CancellationToken openingCancellationToken = default)
    {
        openingCancellationToken.ThrowIfCancellationRequested();
        if (!WindowWait.TryBegin(Session, out var wait))
        {
            return new ShellPageResult<TResult>.NotOpened(Session.Reject(NavigationResult.Rejected));
        }

        using var dependency = wait;
        var opening = await Pages.OpenResultAsync(target, input, options, openingCancellationToken)
            .ConfigureAwait(false);
        return await opening.Completion.ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(TInput input,
        Func<PageContext<TInput, TResult>, ShellPageContent> contentFactory,
        CancellationToken openingCancellationToken = default)
    {
        openingCancellationToken.ThrowIfCancellationRequested();
        if (!WindowWait.TryBegin(Session, out var wait))
        {
            return new ShellPageResult<TResult>.NotOpened(Session.Reject(NavigationResult.Rejected));
        }

        using var dependency = wait;
        var admission = await WaitForHostAsync(openingCancellationToken).ConfigureAwait(false);
        if (admission != NavigationResult.Completed)
        {
            return new ShellPageResult<TResult>.NotOpened(admission);
        }

        return await Session.Navigator.PushForResultAsync(input, contentFactory, openingCancellationToken)
            .ConfigureAwait(false);
    }

    private Task<NavigationResult> Open(ShellPageRequest request, PageOperation operation, CancellationToken token,
        PageSource source = PageSource.Request)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Validate(operation);
        return IsWindow || !_stopping && _attached is { Task.IsCompletedSuccessfully: true } && !Session.IsDisposed
            ? PageOpening.OpenAsync(Session, request, token, operation: operation, source: source)
            : WaitAndOpenAsync(request, operation, token, source);
    }

    private async Task<NavigationResult> WaitAndOpenAsync(ShellPageRequest request, PageOperation operation,
        CancellationToken token, PageSource source)
    {
        var admission = await WaitForHostAsync(token).ConfigureAwait(false);
        return admission == NavigationResult.Completed
            ? await PageOpening.OpenAsync(Session, request, token, operation: operation, source: source)
                .ConfigureAwait(false)
            : admission;
    }

    internal event Action? HistoryChanged;
    internal void RefreshHistory() => HistoryChanged?.Invoke();

    internal void Connected() => _attached?.TrySetResult(true);

    internal void Disconnected()
    {
        if (!_stopping && !Session.IsDisposed && _attached is { Task.IsCompletedSuccessfully: true })
        {
            _attached = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    internal async ValueTask<NavigationResult> WaitForHostAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (Session.IsDisposed || _stopping)
        {
            return NavigationResult.HostUnavailable;
        }

        if (_attached is { } pending && !pending.Task.IsCompletedSuccessfully)
        {
            // A guard may be waiting for a host that only this navigation can reveal.
            if (NavigationCallback.IsActive)
            {
                return NavigationResult.HostUnavailable;
            }

            if (!Session.Queue.TryReserve())
            {
                return Session.Reject(NavigationResult.QueueFull);
            }

            try
            {
                if (!await pending.Task.WaitAsync(token).ConfigureAwait(false))
                {
                    return NavigationResult.HostUnavailable;
                }
            }
            finally
            {
                Session.Queue.Release();
            }
        }

        return !_stopping && !Session.IsDisposed && (IsWindow || Session.AttachedShell is not null)
            ? NavigationResult.Completed
            : NavigationResult.HostUnavailable;
    }

    /// <summary>Ends pending requests and releases this region's pages. The window root belongs to its session.</summary>
    /// <exception cref="InvalidOperationException">A running operation would have to wait for itself
    /// in this region or one of its descendants.</exception>
    public ValueTask DisposeAsync() => CloseAsync(fromOwner: false);

    internal ValueTask DisposeFromOwnerAsync() => CloseAsync(fromOwner: true);

    private async ValueTask CloseAsync(bool fromOwner)
    {
        if (IsWindow)
        {
            return;
        }

        if (!fromOwner)
        {
            Session.VerifyCanDispose();
        }

        _stopping = true;
        _attached!.TrySetResult(false);
        if (Session.Region is { } node)
        {
            await Dispatcher.UIThread.InvokeAsync(node.Remove);
        }

        await Session.DisposeFromOwnerAsync().ConfigureAwait(false);
    }
}
