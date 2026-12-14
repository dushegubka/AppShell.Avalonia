namespace AppShell.Avalonia.Navigation.Session;

using global::Avalonia.Controls;
using global::Avalonia.Threading;

/// <summary>Closes one navigation context exactly once. Window close and explicit disposal share the same drain.</summary>
internal sealed class SessionLifetime : IAsyncDisposable
{
    private const string RecursiveEventDisposal =
        "Dispose the session outside its event handler. Session shutdown waits for that handler.";

    private readonly NavigationContext _owner;
    private readonly CancellationTokenSource _source = new();
    private TopLevel? _window;
    private Task _pendingCreation = Task.CompletedTask;
    private Task _drain = Task.CompletedTask;

    internal SessionLifetime(NavigationContext owner)
    {
        _owner = owner;
        Token = _source.Token;
    }

    internal CancellationToken Token { get; }
    internal bool IsClosed { get; private set; }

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

    public async ValueTask DisposeAsync()
    {
        if (_owner.EventSource?.IsExecutingHandler() == true)
        {
            throw new InvalidOperationException(RecursiveEventDisposal);
        }

        try
        {
            await Dispatcher.UIThread.InvokeAsync(Close).GetTask().ConfigureAwait(false);
        }
        finally
        {
            await _drain.ConfigureAwait(false);
        }
    }

    private void OnWindowClosed(object? sender, EventArgs args) => Close();

    private void Close()
    {
        if (IsClosed)
        {
            return;
        }

        IsClosed = true;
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

            try
            {
                CancelAndDispose(_source);
            }
            finally
            {
                ReleasePages(openingRoots);
            }
        }
    }

    private void ReleasePages(Task[] openingRoots)
    {
        try
        {
            _owner.ReleasePages();
        }
        finally
        {
            _drain = DrainAsync(openingRoots);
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
