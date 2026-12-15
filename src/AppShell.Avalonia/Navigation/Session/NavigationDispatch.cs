namespace AppShell.Avalonia.Navigation.Session;

using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;

/// <summary>Reuses the dispatcher delegate for serial requests in one navigation context.</summary>
internal sealed class NavigationDispatch
{
    private readonly NavigationContext _session;
    private readonly Func<Task<NavigationResult>> _run;
    private Func<AppShell, Task<NavigationResult>>? _operation;
    private CancellationToken _token;

    internal NavigationDispatch(NavigationContext session)
    {
        _session = session;
        _run = RunOnUiThreadAsync;
    }

    internal Task<NavigationResult> InvokeAsync(Func<AppShell, Task<NavigationResult>> operation,
        CancellationToken token)
    {
        _operation = operation;
        _token = token;

        // TabControl selection notifications can run before the selected content is ready.
        return Dispatcher.UIThread.InvokeAsync(_run);
    }

    private async Task<NavigationResult> RunOnUiThreadAsync()
    {
        // Only this callback consumes the arguments. Never retain a completed page or its token in the cache.
        var operation = _operation!;
        var cancellationToken = _token;
        _operation = null;
        _token = default;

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

        // Native Navigating handlers are opaque. Carry reentry protection across every await.
        using var callback = new NavigationCallback();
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
    }
}
