namespace AppShell.Avalonia.Overlays.Hosting;

using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class OverlayCompletion<TResult> : IOverlayCompletion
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

    internal OverlayPresentation CreatePresentation(object content, OverlayKind kind, int hostVersion)
    {
        _presentation = new OverlayPresentation(content, this, kind, hostVersion);
        return _presentation;
    }

    public void Close(OverlayDismissal reason) => Finish(new OverlayResult<TResult>.Closed(reason));

    internal void Finish(OverlayResult<TResult> result) => End(result, null);

    public void Fail(Exception exception) => End(null, exception);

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
                if (failure is not null || result is OverlayResult<TResult>.Closed
                    {
                        Reason: OverlayDismissal.OwnerClosed or OverlayDismissal.OwnerInactive or
                        OverlayDismissal.HostClosed
                    })
                {
                    previousHost?.Motion.Stop(current);
                }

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
        current.Detach();
        if (current.IsToast)
        {
            current.Toast.Lifetime?.Dispose();
            current.Toast.Lifetime = null;
            previousHost?.Stack.RemoveToast(current);
            return;
        }

        var modal = current.Modal;
        modal.Services = null;
        var guard = modal.Guard;
        modal.Guard = null;
        try
        {
            guard?.Dispose();
        }
        finally
        {
            previousHost?.Modals.TryRemove(current);
        }
    }
}
