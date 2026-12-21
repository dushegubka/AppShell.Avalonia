namespace AppShell.Avalonia.Navigation.Session;

using global::Avalonia.Controls;
using Events.Delivery;
using Sections;
using Lifetimes;
using global::AppShell.Avalonia.Lifecycle.Execution;
using global::Avalonia.Threading;

/// <summary>Closes one navigation context exactly once. Window close and explicit disposal share the same drain.</summary>
internal sealed class SessionLifetime : IAsyncDisposable
{
    private const string RecursiveFactoryDisposal =
        "A page factory cannot dispose a navigation owner that is waiting for it.";

    private const string RecursiveCallbackDisposal =
        "Dispose the session outside its own event handlers, lifecycle operations and page cleanup callbacks.";

    private readonly NavigationContext _owner;
    private readonly CancellationTokenSource _source = new();
    private TopLevel? _window;
    private Task _pendingCreation = Task.CompletedTask;
    private volatile TaskCompletionSource<Task>? _shutdown;

    internal SessionLifetime(NavigationContext owner)
    {
        _owner = owner;
        Token = _source.Token;
    }

    internal CancellationToken Token { get; }
    internal bool IsClosed => _shutdown is not null;

    internal bool HasPendingCreation => !Volatile.Read(ref _pendingCreation).IsCompleted;

    internal void TrackCreation(Task task) => _pendingCreation = task;

    internal void Observe(TopLevel? window)
    {
        if (ReferenceEquals(_window, window))
        {
            return;
        }

        if (_window is not null)
        {
            _window.Closed -= OnWindowClosed;
        }

        _window = window;
        if (_window is not null)
        {
            _window.Closed += OnWindowClosed;
        }
    }

    internal void VerifyCanDispose()
    {
        if (NavigationCallback.IsCreatingFor(Token) || SectionRoots.IsCreatingFor(Token))
        {
            throw new InvalidOperationException(RecursiveFactoryDisposal);
        }

        if (PageRelease.WaitsFor(Token) || EventRun.OwnedBy(Token) || LifecycleExecution.OwnedBy(Token))
        {
            throw new InvalidOperationException(RecursiveCallbackDisposal);
        }
    }

    public ValueTask DisposeAsync() => DisposeAsync(checkForSelfWait: true);

    // Window.Closed and the parent's release queue do not wait inside the initiating callback.
    internal ValueTask DisposeFromOwnerAsync() => DisposeAsync(checkForSelfWait: false);

    private async ValueTask DisposeAsync(bool checkForSelfWait)
    {
        if (checkForSelfWait)
        {
            VerifyCanDispose();
        }

        if (_shutdown is { } pending)
        {
            await pending.Task.Unwrap().ConfigureAwait(false);
            return;
        }

        try
        {
            // The desktop lifetime can stop the dispatcher as soon as the last Closed handler returns.
            if (Dispatcher.UIThread.CheckAccess())
            {
                Close();
            }
            else
            {
                var queued = Dispatcher.UIThread.InvokeAsync(Close, DispatcherPriority.Normal, Token).GetTask();
                try
                {
                    await queued.ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (queued.IsCanceled && IsClosed)
                {
                    // Closed ran first and cancelled this pending dispatch. Both calls share the drain below.
                }
            }
        }
        finally
        {
            if (_shutdown is { } shutdown)
            {
                await shutdown.Task.Unwrap().ConfigureAwait(false);
            }
        }
    }

    private void OnWindowClosed(object? sender, EventArgs args) => Close();

    private void Close()
    {
        if (IsClosed)
        {
            return;
        }

        // An observer can call DisposeAsync again before the final page releases have been queued.
        var shutdown = new TaskCompletionSource<Task>(TaskCreationOptions.RunContinuationsAsynchronously);
        _shutdown = shutdown;
        Observe(null);
        var openingRoots = _owner.PendingRootCreations();
        try
        {
            _owner.CloseHost();
        }
        finally
        {
            _owner.Navigator.ClearSubscribers();

            // The application owns the providers. Drop the references without disposing them.
            _owner.RegistrationServices = null;
            _owner.PageServices = null;
            _owner.PageScopeFactory = null;
            _owner.ClearRegistrations();

            try
            {
                CancelAndDispose(_source);
            }
            finally
            {
                ReleasePages(openingRoots, shutdown);
            }
        }
    }

    private void ReleasePages(Task[] openingRoots, TaskCompletionSource<Task> shutdown)
    {
        try
        {
            _owner.ReleasePages();
        }
        finally
        {
            shutdown.SetResult(DrainAsync(openingRoots));
        }
    }

    private async Task DrainAsync(Task[] openingRoots)
    {
        try
        {
            await _pendingCreation.ConfigureAwait(false);
            await Task.WhenAll(openingRoots).ConfigureAwait(false);
            await _owner.Pages.WhenReleasedAsync().ConfigureAwait(false);
        }
        finally
        {
            _owner.Pages.ClearSubscribers();
        }

        if (_owner.EventSource is { } events)
        {
            await events.WhenDrainedAsync().ConfigureAwait(false);
        }

        await _owner.Overlays.WhenRegisteredOverlaysReleasedAsync().ConfigureAwait(false);
    }

    internal void CancelAndDispose(CancellationTokenSource? source)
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
            _owner.Pages.ReportFailure(exception);
        }
        finally
        {
            source.Dispose();
        }
    }
}
