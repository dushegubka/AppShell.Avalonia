namespace AppShell.Avalonia.Navigation.Regions;

using Contracts;
using Events;
using Pages;
using Registration;
using Results;
using Session;
using global::Avalonia.Threading;

/// <summary>A nested navigation stack owned by one page in one window.</summary>
/// <remarks>
/// Bind an instance to a single NavigationPage using AppShell.Region. A temporary detach preserves
/// the stack. A replacement host must be empty and both hosts idle with no native modal open.
/// A request made without a host waits for attachment, caller cancellation or disposal.
/// The parent page owns attached regions. Dispose an unused region to finish its pending requests.
/// </remarks>
public sealed class NavigationRegion : IRegionNavigation
{
    private volatile TaskCompletionSource<bool>? _attached;

    /// <summary>Requests made before the first attachment wait for it or for caller cancellation.</summary>
    public NavigationRegion()
    {
        Session = new AppShellSession();
        _attached = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    internal NavigationRegion(AppShellSession session)
    {
        Session = session;
    }

    /// <summary>Bind the local overlay host to this session to scope presentations to the region.</summary>
    public AppShellSession Session { get; }

    public NavigationRegionId Id { get; } = new(Guid.NewGuid());

    internal bool IsWindow => _attached is null;
    public IRegionNavigation? Parent => Session.Region?.Parent;
    public IRegionNavigation Root => Session.Region?.Parent.Root ?? this;
    public NavigationSnapshot Current => Session.Navigation.Current;
    public bool CanGoBack => Session.Navigation.CanGoBack;
    public INavigationEvents NavigationEvents => Session.NavigationEvents;

    /// <summary>Give this visible region priority for Back without opening a page.</summary>
    public void Activate()
    {
        Dispatcher.UIThread.VerifyAccess();
        Session.Region?.Activate();
    }

    public Task<NavigationResult> PushAsync(ShellPageRequest page, CancellationToken cancellationToken = default) =>
        OpenAsync(page, PageOperation.Push, cancellationToken);

    /// <inheritdoc cref="IAppShellStackNavigation.ReplaceStackAsync"/>
    public Task<NavigationResult> ReplaceStackAsync(ShellPageRequest page,
        CancellationToken cancellationToken = default) =>
        OpenAsync(page, PageOperation.ReplaceStack, cancellationToken);

    private RegionPages? _pages;
    private RegionPages Pages => _pages ?? LazyInitializer.EnsureInitialized(ref _pages, () => new RegionPages(this));

    public Task<NavigationResult> PushAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        ShellPageOptions? options = null, CancellationToken cancellationToken = default) =>
        Pages.OpenAsync(target, input, options, PageOperation.Push, cancellationToken);

    /// <inheritdoc cref="IAppShellViewModelNavigation.ReplaceStackAsync{TInput}"/>
    public Task<NavigationResult> ReplaceStackAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        ShellPageOptions? options = null, CancellationToken cancellationToken = default) =>
        Pages.OpenAsync(target, input, options, PageOperation.ReplaceStack, cancellationToken);

    public Task<ShellPageResult<TResult>> PushForResultAsync<TInput, TResult>(ShellPageTarget<TInput, TResult> target,
        TInput input, ShellPageOptions? options = null, CancellationToken cancellationToken = default) =>
        Pages.OpenForResultAsync(target, input, options, cancellationToken);

    private async Task<NavigationResult> OpenAsync(ShellPageRequest page, PageOperation operation,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(page);
        if (!await WaitForHostAsync(token).ConfigureAwait(false))
        {
            return NavigationResult.HostUnavailable;
        }

        return await PageOpening.OpenAsync(Session, page, token, operation: operation).ConfigureAwait(false);
    }

    internal event Action? HistoryChanged;
    internal void RefreshHistory() => HistoryChanged?.Invoke();

    internal void Connected() => _attached?.TrySetResult(true);

    internal void Disconnected()
    {
        if (!Session.IsDisposed && _attached is { Task.IsCompletedSuccessfully: true })
        {
            _attached = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    internal async ValueTask<bool> WaitForHostAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (Session.IsDisposed ||
            _attached is { } pending && !await pending.Task.WaitAsync(token).ConfigureAwait(false))
        {
            return false;
        }

        return !Session.IsDisposed && Session.AttachedShell is not null;
    }

    /// <summary>Back starts in this region. A local call returns NoHistory at an unhandled root.</summary>
    public Task<NavigationResult> GoBackAsync(CancellationToken cancellationToken = default) =>
        Session.Navigation.GoBackAsync(cancellationToken);

    /// <summary>Ends pending requests and releases this region's pages. The window root belongs to its session.</summary>
    public async ValueTask DisposeAsync()
    {
        if (IsWindow)
        {
            return;
        }

        _attached!.TrySetResult(false);
        if (Session.Region is { } node)
        {
            await Dispatcher.UIThread.InvokeAsync(node.Remove);
        }

        await Session.DisposeAsync().ConfigureAwait(false);
    }
}
