namespace AppShell.Avalonia.Overlays.Dismissal;

using global::Avalonia.Logging;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class ModalDismissalGuard : IDisposable
{
    private const string GuardFailed = "The modal dismissal check failed: {Error}.";
    private const string CancellationFailed = "A modal dismissal cancellation callback failed: {Error}.";
    private readonly AppShellOverlayHost _host;
    private readonly OverlayPresentation _owner;
    private readonly Func<OverlayDismissRequest, ValueTask<bool>> _canDismiss;
    private readonly Func<string, CancellationToken, Task<bool>> _confirm;
    private readonly Action<OverlayDismissal> _finish;
    private CancellationTokenSource? _attempt;
    private bool _disposed;

    public ModalDismissalGuard(AppShellOverlayHost host, OverlayPresentation owner,
        Func<OverlayDismissRequest, ValueTask<bool>> canDismiss, Func<string, CancellationToken, Task<bool>> confirm,
        Action<OverlayDismissal> finish)
    {
        _host = host;
        _owner = owner;
        _canDismiss = canDismiss;
        _confirm = confirm;
        _finish = finish;
    }

    public void Request(OverlayDismissal reason, ModalDismissTrigger trigger)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => Request(reason, trigger));
            return;
        }

        if (_disposed || _attempt is not null)
        {
            return;
        }

        if (!_host.Modals.IsActiveModal(_owner))
        {
            _finish(reason);
            return;
        }

        var attempt = new CancellationTokenSource();
        _attempt = attempt;

        // Let native Closing finish cancelling the gesture before any confirmation or approved dismissal.
        Dispatcher.UIThread.Post(() => _ = EvaluateAsync(reason, trigger, attempt));
    }

    public void Dispose()
    {
        _disposed = true;
        if (_attempt is { } attempt)
        {
            CancelAttempt(attempt);
        }
    }

    private async Task EvaluateAsync(OverlayDismissal reason, ModalDismissTrigger trigger,
        CancellationTokenSource attempt)
    {
        var token = attempt.Token;
        var approved = false;
        try
        {
            if (token.IsCancellationRequested)
            {
                return;
            }

            approved = await _canDismiss(new OverlayDismissRequest(reason, trigger, token,
                message => token.IsCancellationRequested ? Task.FromResult(false) : _confirm(message, token)));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, GuardFailed, exception);
        }
        finally
        {
            CancelAttempt(attempt);
            _attempt = null;
            attempt.Dispose();
        }

        if (!_disposed && approved)
        {
            _finish(reason);
        }
    }

    private void CancelAttempt(CancellationTokenSource attempt)
    {
        try
        {
            attempt.Cancel();
        }
        catch (AggregateException exception)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, CancellationFailed, exception);
        }
    }
}
