namespace AppShell.Avalonia.Overlays.Toasts.Plans;

using global::Avalonia.Logging;

internal sealed class BackgroundToastDecision
{
    private readonly CancellationTokenSource _source = new();
    private Task? _cancellation;

    public CancellationToken Token => _source.Token;

    public void Cancel() => _cancellation ??= _source.CancelAsync();

    public async ValueTask DisposeAsync()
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
