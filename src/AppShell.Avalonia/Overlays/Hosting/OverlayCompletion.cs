namespace AppShell.Avalonia.Overlays.Hosting;

using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class OverlayCompletion<TResult>
{
    private readonly TaskCompletionSource<OverlayResult<TResult>> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private AppShellOverlayHost? _host;
    private OverlayPresentation? _presentation;
    private bool _finished;

    internal OverlayCompletion(AppShellOverlayHost host)
    {
        _host = host;
    }

    internal Task<OverlayResult<TResult>> Task => _completion.Task;

    internal OverlayPresentation CreatePresentation(object content)
    {
        _presentation = new OverlayPresentation(content, Close);
        return _presentation;
    }

    internal void Close(OverlayDismissal reason) => Finish(new OverlayResult<TResult>.Closed(reason));

    internal void Finish(OverlayResult<TResult> result) => End(result, null);

    internal void Fail(Exception exception) => End(null, exception);

    internal void RequestCancellation()
    {
        if (_presentation is { } current)
        {
            current.RequestDismiss(OverlayDismissal.Cancelled);
        }
        else
        {
            Close(OverlayDismissal.Cancelled);
        }
    }

    private void End(OverlayResult<TResult>? result, Exception? failure)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => End(result, failure));
            return;
        }

        if (_finished)
        {
            return;
        }

        _finished = true;
        var previousHost = _host;
        _host = null;
        var current = _presentation;
        _presentation = null;
        try
        {
            if (current is not null)
            {
                Release(previousHost, current);
            }

            if (failure is null)
            {
                _completion.TrySetResult(result!);
            }
            else
            {
                _completion.TrySetException(failure);
            }
        }
        catch (Exception exception)
        {
            _completion.TrySetException(exception);
        }
    }

    private static void Release(AppShellOverlayHost? previousHost, OverlayPresentation current)
    {
        current.IsClosed = true;
        current.ModalServices = null;
        var guard = current.DismissalGuard;
        current.DismissalGuard = null;
        try
        {
            guard?.Dispose();
        }
        finally
        {
            current.ToastLifetime?.Dispose();
            if (previousHost is not null && !previousHost.Modals.TryRemove(current))
            {
                previousHost.Stack.RemoveToast(current);
            }
        }
    }
}
