namespace AppShell.Avalonia.Overlays.Hosting;

using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;

internal static class OverlayOperation
{
    internal static Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(OverlayServices services,
        TInput input, Func<OverlayContext<TInput, TResult>, object>? contentFactory,
        Action<AppShellOverlayHost, OverlayPresentation> show,
        TimeSpan? duration, CancellationToken cancellationToken, OverlayKind kind,
        NestedModalRequest? nested = null)
    {
        if (contentFactory is null)
        {
            return Task.FromException<OverlayResult<TResult>>(new ArgumentNullException(nameof(contentFactory)));
        }

        if (duration is { } timeout && !ToastLifetime.IsValidDuration(timeout))
        {
            return Task.FromException<OverlayResult<TResult>>(new ArgumentOutOfRangeException(nameof(duration)));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult<OverlayResult<TResult>>(
                new OverlayResult<TResult>.Closed(OverlayDismissal.Cancelled));
        }

        var canGuardDismissal = kind is OverlayKind.Modal or OverlayKind.Popup;
        var useDefaultToastDuration = kind == OverlayKind.TextToast;
        var usePolicyDefault = useDefaultToastDuration && duration is null;
        var toastDuration = usePolicyDefault ? services.DefaultToastDuration : duration;
        var session = services.Session;
        return Dispatcher.UIThread.InvokeAsync(async () =>
        {
            if (services.PageLifetime.IsCancellationRequested)
            {
                return new OverlayResult<TResult>.Closed(OverlayDismissal.OwnerClosed);
            }

            var host = session.Host;
            if (host is null)
            {
                return new OverlayResult<TResult>.Closed(OverlayDismissal.HostClosed);
            }

            if (nested is { } child &&
                host.Modals.GetChildModalRejection(child.Owner, child.ParentVisibility, child.IsFixedDialog) is
                    { } rejection)
            {
                return new OverlayResult<TResult>.Closed(rejection);
            }

            if (cancellationToken.IsCancellationRequested)
            {
                return new OverlayResult<TResult>.Closed(OverlayDismissal.Cancelled);
            }

            if (kind == OverlayKind.InteractiveToast && host.Plans.QueueIsFull(true))
            {
                return new OverlayResult<TResult>.Closed(OverlayDismissal.QueueFull);
            }

            var queue = kind == OverlayKind.Modal && nested is null ? host.Modals.Queue : null;
            if (queue is not null && await queue.EnterAsync(host.Modals.Current is not null,
                    host.MaxPendingModals, cancellationToken, services.PageLifetime) is { } refused)
            {
                return new OverlayResult<TResult>.Closed(refused);
            }

            try
            {
                if (!ReferenceEquals(host, session.Host))
                {
                    return new OverlayResult<TResult>.Closed(OverlayDismissal.HostClosed);
                }

                var completion = new OverlayCompletion<TResult>(host);
                using var registration = cancellationToken.Register(() => completion.Close(OverlayDismissal.Cancelled));
                using var ownerRegistration =
                    services.PageLifetime.Register(() => completion.Close(OverlayDismissal.OwnerClosed));
                if (completion.Task.IsCompleted)
                {
                    return await completion.Task;
                }

                var context = new OverlayContext<TInput, TResult>(input, completion, canGuardDismissal);
                try
                {
                    var content = contentFactory(context);
                    if (cancellationToken.IsCancellationRequested)
                    {
                        completion.Close(OverlayDismissal.Cancelled);
                    }
                    else if (services.PageLifetime.IsCancellationRequested)
                    {
                        completion.Close(OverlayDismissal.OwnerClosed);
                    }
                    else if (!ReferenceEquals(host, session.Host))
                    {
                        completion.Close(OverlayDismissal.HostClosed);
                    }

                    if (completion.Task.IsCompleted)
                    {
                        return await completion.Task;
                    }

                    var current = completion.CreatePresentation(content, kind);
                    if (canGuardDismissal)
                    {
                        current.Modal.Services = services;
                        context.SetModalOwner(current);
                    }

                    if (context.Dismissal?.CanDismissAsync is { } guard)
                    {
                        current.Modal.Guard = new ModalDismissalGuard(current, guard);
                    }

                    if (toastDuration is { } visibleFor)
                    {
                        current.Toast.Lifetime = new ToastLifetime(services.Clock, visibleFor, usePolicyDefault,
                            () => completion.Close(OverlayDismissal.TimedOut));
                    }

                    try
                    {
                        show(host, current);
                        // Once mounted, the modal stack owns the slot. Its removal can advance
                        // the queue before the previous caller resumes.
                        queue?.Leave(host.Modals.Current is not null);
                        queue = null;
                    }
                    catch
                    {
                        completion.Close(OverlayDismissal.Dismissed);
                        if (completion.Task.IsFaulted)
                        {
                            await completion.Task;
                        }

                        throw;
                    }

                    return await completion.Task;
                }
                finally
                {
                    context.Detach();
                }
            }
            finally
            {
                queue?.Leave(host.Modals.Current is not null);
            }
        });
    }
}
