namespace AppShell.Avalonia.Overlays.Toasts.Plans;

using global::Avalonia.Logging;
using global::Avalonia.Threading;

internal sealed class BackgroundToastDecision
{
    private readonly CancellationTokenSource _source = new();
    private Task? _cancellation;
    private ToastPlanScheduler? _owner;

    internal BackgroundToastDecision(ToastPlanScheduler owner)
    {
        _owner = owner;
    }

    // Only the UI thread reads or writes the owner. Reset can release the entire
    // visual tree even if application code has not finished processing cancellation.
    internal void Detach() => _owner = null;

    internal async Task EvaluateAsync(IToastPlanPolicy policy, ToastStackSnapshot snapshot, long revision)
    {
        // A late worker must not initialize a new application's dispatcher after the host closes.
        var dispatcher = Dispatcher.UIThread;
        ToastStackPlan? plan = null;
        Exception? error = null;
        try
        {
            var token = _source.Token;
            plan = await Task.Run(() => policy.Decide(snapshot, token), token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            error = exception;
        }

        dispatcher.Post(() =>
        {
            var owner = _owner;
            _owner = null;
            _ = DisposeAsync();
            owner?.CompleteBackground(plan, error, snapshot, revision);
        });
    }

    internal void Cancel() => _cancellation ??= _source.CancelAsync();

    private async ValueTask DisposeAsync()
    {
        try
        {
            if (_cancellation is { } cancellation)
            {
                await cancellation.ConfigureAwait(false);
            }
        }
        catch (Exception exception)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, ToastPlanScheduler.PolicyFailure, exception);
        }
        finally
        {
            _source.Dispose();
        }
    }
}
