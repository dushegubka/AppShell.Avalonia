namespace AppShell.Avalonia.Navigation.Regions;

using Contracts;
using Session;
using global::Avalonia.Controls;
using DeepLinks;
using Events;
using Lifetimes;
using Pages;
using Registration;
using Results;
using Sections;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::Avalonia.Threading;

/// <summary>A local navigator attached to one NavigationPage. The owning page controls the stack's lifetime.</summary>
/// <remarks>Local openings wait for attachment. Pass a cancellation token when a view may never appear.
/// A replacement host must be empty and idle. Close native modal pages before moving a stack.</remarks>
public sealed class NavigationRegion : INavigator
{
    private const string NotAttached = "Use Root after the region is attached to its window.";
    private volatile TaskCompletionSource<bool>? _attached;
    private volatile bool _stopping;
    private RegionPages? _pages;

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
    internal bool IsWindow => _attached is null;
    private RegionPages Pages => _pages ?? LazyInitializer.EnsureInitialized(ref _pages, () => new RegionPages(this));

    /// <summary>Maximum requests waiting for this stack, excluding the current transition.
    /// The default is 64. Zero allows only immediate dispatch. Overflow returns NavigationResult.QueueFull.</summary>
    public int MaxPendingNavigations
    {
        get => Session.Queue.Limit;
        init => Session.Queue.Limit = value;
    }

    public NavigationRegionId Id { get; } = new(Guid.NewGuid());

    public INavigator? Parent => Session.Region?.Parent;

    /// <summary>The owning window. Before first attachment it is unknown and access throws.</summary>
    public INavigator Root => IsWindow ? this : Parent?.Root ?? throw new InvalidOperationException(NotAttached);

    public NavigationSnapshot Current => Session.Navigator.Current;
    public bool CanGoBack => Session.Navigator.CanGoBack;
    public INavigationEvents NavigationEvents => Session.NavigationEvents;
    public ShellDeepLinks Links => Session.GetLinks();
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

    public Task<ShellPageScope?> GetCurrentPageAsync(CancellationToken cancellationToken = default) =>
        Session.Navigator.GetCurrentPageAsync(cancellationToken);

    public Task<NavigationResult> PopToAsync(ShellPageScope target, CancellationToken cancellationToken = default) =>
        Session.Navigator.PopToAsync(target, cancellationToken);

    public Task<NavigationResult> GoBackAsync(CancellationToken cancellationToken = default) =>
        Session.Navigator.GoBackAsync(cancellationToken);

    public Task<NavigationResult> PushAsync(ShellPageTarget target, PageOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Pages.OpenTargetAsync(target, options, PageOperation.Push, cancellationToken);

    public Task<NavigationResult> ReplaceAsync(ShellPageTarget target, PageOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Pages.OpenTargetAsync(target, options, PageOperation.Replace, cancellationToken);

    public Task<NavigationResult> ReplaceStackAsync(ShellPageTarget target, PageOptions? options = null,
        CancellationToken cancellationToken = default) =>
        Pages.OpenTargetAsync(target, options, PageOperation.ReplaceStack, cancellationToken);

    public Task<NavigationResult> PushAsync(ShellPageRequest page, CancellationToken cancellationToken = default) =>
        Open(page, PageOperation.Push, cancellationToken);

    public Task<NavigationResult> ReplaceAsync(ShellPageRequest page, CancellationToken cancellationToken = default) =>
        Open(page, PageOperation.Replace, cancellationToken);

    /// <inheritdoc cref="IPageNavigator.ReplaceStackAsync(ShellPageRequest,CancellationToken)"/>
    public Task<NavigationResult> ReplaceStackAsync(ShellPageRequest page,
        CancellationToken cancellationToken = default) =>
        Open(page, PageOperation.ReplaceStack, cancellationToken);

    public Task<NavigationResult> PushAsync<TPage>(PageOptions? options = null,
        CancellationToken cancellationToken = default)
        where TPage : Page => Open(PageRequestFactory.Registered(Session, typeof(TPage), options, null),
        PageOperation.Push, cancellationToken, PageSource.Di);

    public Task<NavigationResult> PushViewModelAsync<TModel>(PageOptions? options = null,
        CancellationToken cancellationToken = default) where TModel : class =>
        Pages.OpenModelAsync(typeof(TModel), options, cancellationToken);

    public Task<NavigationResult> PushViewModelAsync(object viewModel, PageOptions? options = null,
        string? title = null, Func<CancellationToken, ValueTask<bool>>? canLeave = null,
        CancellationToken cancellationToken = default) =>
        Pages.OpenInstanceAsync(viewModel, options, title, canLeave, cancellationToken);

    public Task<NavigationResult> PushAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        PageOptions? options = null, CancellationToken cancellationToken = default) =>
        Pages.OpenAsync(target, input, options, PageOperation.Push, cancellationToken);

    public Task<NavigationResult> ReplaceAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        PageOptions? options = null, CancellationToken cancellationToken = default) =>
        Pages.OpenAsync(target, input, options, PageOperation.Replace, cancellationToken);

    /// <inheritdoc cref="INavigator.ReplaceStackAsync{TInput}"/>
    public Task<NavigationResult> ReplaceStackAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        PageOptions? options = null, CancellationToken cancellationToken = default) =>
        Pages.OpenAsync(target, input, options, PageOperation.ReplaceStack, cancellationToken);

    public async Task<NavigationResult> PushAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target,
        TInput input, PageOptions? options = null, CancellationToken cancellationToken = default)
    {
        var opening = await Pages.OpenResultAsync(target, input, options, cancellationToken).ConfigureAwait(false);
        return opening.Status;
    }

    public async Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(
        ShellPageTarget<TInput, TResult> target,
        TInput input, PageOptions? options = null, CancellationToken openingCancellationToken = default)
    {
        var opening = await Pages.OpenResultAsync(target, input, options, openingCancellationToken)
            .ConfigureAwait(false);
        return await opening.Completion.ConfigureAwait(false);
    }

    public async Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(TInput input,
        Func<PageContext<TInput, TResult>, ShellPageContent> contentFactory,
        CancellationToken openingCancellationToken = default)
    {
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
        PageOpening.ValidateReplacement(operation, request.Options);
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
    public async ValueTask DisposeAsync()
    {
        if (IsWindow)
        {
            return;
        }

        _stopping = true;
        _attached!.TrySetResult(false);
        if (Session.Region is { } node)
        {
            await Dispatcher.UIThread.InvokeAsync(node.Remove);
        }

        await Session.DisposeAsync().ConfigureAwait(false);
    }
}
