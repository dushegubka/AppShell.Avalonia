namespace AppShell.Avalonia.Overlays.Dismissal;

using global::Avalonia.Logging;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class ModalDismissalGuard : IDisposable
{
    private const string GuardFailed = "The modal dismissal check failed: {Error}.";
    private const string CancellationFailed = "A modal dismissal cancellation callback failed: {Error}.";
    private OverlayPresentation? _owner;
    private Func<OverlayDismissRequest, ValueTask<bool>>? _canDismiss;
    private CancellationTokenSource? _attempt;

    public ModalDismissalGuard(OverlayPresentation owner, Func<OverlayDismissRequest, ValueTask<bool>> canDismiss)
    {
        _owner = owner;
        _canDismiss = canDismiss;
    }

    public void Request(OverlayDismissal reason, ModalDismissTrigger trigger)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => Request(reason, trigger));
            return;
        }

        if (_owner is not { } owner || _attempt is not null)
        {
            return;
        }

        if (!IsActive(owner))
        {
            return;
        }

        _attempt = new CancellationTokenSource();
        // Let native Closing finish cancelling the gesture before any confirmation or approved dismissal.
        Dispatcher.UIThread.Post(() => _ = EvaluateAsync(reason, trigger));
    }

    public void Dispose()
    {
        // The application can keep its dismissal request or ignore cancellation.
        Volatile.Write(ref _owner, null);
        _canDismiss = null;
        EndAttempt();
    }

    private async Task EvaluateAsync(OverlayDismissal reason, ModalDismissTrigger trigger)
    {
        if (_attempt is null || _canDismiss is null)
        {
            return;
        }

        var token = _attempt.Token;
        bool approved;
        try
        {
            if (_owner is not { } current || !IsActive(current))
            {
                return;
            }

            approved = await _canDismiss(new OverlayDismissRequest(reason, trigger, token,
                message => ConfirmAsync(message, token)));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, GuardFailed, exception);
            return;
        }
        finally
        {
            EndAttempt();
        }

        if (approved && _owner is { } owner && IsActive(owner))
        {
            owner.Dismiss(reason);
        }
    }

    private static bool IsActive(OverlayPresentation owner) =>
        owner.Modal.Services?.Session.Host?.Modals.IsActiveModal(owner) == true;

    private Task<bool> ConfirmAsync(string message, CancellationToken token) =>
        !token.IsCancellationRequested && Volatile.Read(ref _owner) is { Modal.Services: { } services } owner
            ? services.ConfirmDismissalAsync(owner, message, token)
            : Task.FromResult(false);

    private void EndAttempt()
    {
        if (_attempt is { } attempt)
        {
            _attempt = null;
            _ = CancelAndDisposeAsync(attempt);
        }
    }

    private async Task CancelAndDisposeAsync(CancellationTokenSource attempt)
    {
        try
        {
            await attempt.CancelAsync().ConfigureAwait(false);
        }
        catch (AggregateException exception)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, CancellationFailed, exception);
        }
        finally
        {
            attempt.Dispose();
        }
    }
}
