namespace AppShell.Avalonia.Overlays.Hosting;

using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;

internal static class OverlayOperation
{
    internal static async Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(OverlayServices services,
        TInput input, Func<OverlayContext<TInput, TResult>, object> contentFactory,
        Action<AppShellOverlayHost, OverlayPresentation> show,
        TimeSpan? duration, CancellationToken cancellationToken, bool useDefaultToastDuration = false,
        bool canGuardDismissal = false, bool canFailAfterShow = false, NestedModalRequest? nested = null)
    {
        ArgumentNullException.ThrowIfNull(contentFactory);
        if (duration is { } timeout && !ToastLifetime.IsValidDuration(timeout))
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return new OverlayResult<TResult>.Closed(OverlayDismissal.Cancelled);
        }

        var usePolicyDefault = useDefaultToastDuration && duration is null;
        var toastDuration = usePolicyDefault ? services.DefaultToastDuration : duration;
        var session = services.Session;
        return await Dispatcher.UIThread.InvokeAsync(async () =>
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

                var current = completion.CreatePresentation(content);
                if (canGuardDismissal)
                {
                    current.ModalServices = services;
                    context.SetModalOwner(current);
                }

                if (canFailAfterShow)
                {
                    current.PresentationFailed = completion.Fail;
                }

                if (canGuardDismissal && context.CanDismissAsync is { } guard)
                {
                    current.DismissalGuard = new ModalDismissalGuard(current, guard);
                }

                if (toastDuration is { } visibleFor)
                {
                    current.ToastLifetime = new ToastLifetime(services.Clock, visibleFor, usePolicyDefault,
                        () => completion.Close(OverlayDismissal.TimedOut));
                }

                try
                {
                    show(host, current);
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
        }).ConfigureAwait(false);
    }
}
