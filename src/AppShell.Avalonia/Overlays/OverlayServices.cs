namespace AppShell.Avalonia.Overlays;

using global::AppShell.Avalonia.Navigation;
using global::Avalonia;
using global::Avalonia.Threading;

internal sealed partial class OverlayServices : IDialogService, IToastService, IPopupService, IBottomSheetService, IModalService
{
    private const string AlreadyHosted = "This AppShellSession already has an overlay host.";
    private readonly AppShellSession _owner;
    private readonly TimeProvider _timeProvider;
    private readonly OverlayServices? _session;
    private readonly CancellationToken _pageLifetime;
    private TimeSpan _defaultToastDuration = TimeSpan.FromSeconds(4);
    private AppShellOverlayHost? _host;
    private bool _closed;

    public OverlayServices(AppShellSession owner, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _owner = owner;
        _timeProvider = timeProvider;
    }

    private OverlayServices(OverlayServices session, CancellationToken pageLifetime)
    {
        _session = session;
        _owner = session._owner;
        _timeProvider = session._timeProvider;
        _pageLifetime = pageLifetime;
    }

    internal OverlayServices ForPage(CancellationToken pageLifetime) => new(this, pageLifetime);

    public event Action? Changed;
    public bool CanDismissTop => _host?.HasDismissibleOverlay == true;

    public TimeSpan DefaultToastDuration
    {
        get => _session?._defaultToastDuration ?? _defaultToastDuration;
        set
        {
            if (!ToastLifetime.IsValidDuration(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _defaultToastDuration = value;
        }
    }

    public void NotifyChanged() => Changed?.Invoke();

    public void Attach(AppShellOverlayHost host)
    {
        if (_closed)
        {
            return;
        }

        if (_host is not null && !ReferenceEquals(_host, host))
        {
            throw new InvalidOperationException(AlreadyHosted);
        }

        _host = host;
    }

    public void Close()
    {
        lock (_registeredGate)
        {
            _closed = true;
        }

        if (_host is { } host)
        {
            Detach(host);
        }
    }

    public void Detach(AppShellOverlayHost host)
    {
        if (ReferenceEquals(_host, host))
        {
            _host = null;
            host.ClosePresentations();
            NotifyChanged();
        }
    }

    public bool TryDismissTop() => _host?.TryDismissTop() == true;

    async Task<bool> IDialogService.ConfirmAsync(string message, CancellationToken cancellationToken)
    {
        var result = await ((IDialogService)this).ShowAsync<string, bool>(
            message, static context => new ConfirmationPrompt(context), cancellationToken).ConfigureAwait(false);
        return result is OverlayResult<bool>.Completed { Value: true };
    }

    private async Task<bool> ConfirmDismissalAsync(OverlayPresentation owner, string message,
        CancellationToken cancellationToken)
    {
        var result = await ShowAsync<string, bool>(message, static context => new ConfirmationPrompt(context),
            (host, presentation) => host.ShowDismissConfirmation(owner, presentation),
            null, cancellationToken).ConfigureAwait(false);
        return result is OverlayResult<bool>.Completed { Value: true };
    }

    async Task<OverlayDismissal> IToastService.Show(
        string message, TimeSpan? duration, CancellationToken cancellationToken)
    {
        var result = await ShowAsync<string, bool>(message, static context => context.Input,
            static (host, presentation) => host.ShowToast(presentation), duration,
            cancellationToken, useDefaultToastDuration: true).ConfigureAwait(false);
        return ((OverlayResult<bool>.Closed)result).Reason;
    }

    async Task<OverlayDismissal> IToastService.Show(
        ToastKey key, string message, TimeSpan? duration, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Value, nameof(key));
        var result = await ShowAsync<string, bool>(message, static context => context.Input,
            (host, presentation) => host.ShowToast(presentation, key), duration,
            cancellationToken, useDefaultToastDuration: true).ConfigureAwait(false);
        return ((OverlayResult<bool>.Closed)result).Reason;
    }

    async Task<bool> IToastService.UpdateAsync(ToastKey key, string message, TimeSpan? duration, double? progress,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Value, nameof(key));
        ArgumentNullException.ThrowIfNull(message);
        if (duration is { } timeout && !ToastLifetime.IsValidDuration(timeout))
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        if (progress is { } fraction && (!double.IsFinite(fraction) || fraction < 0 || fraction > 1))
        {
            throw new ArgumentOutOfRangeException(nameof(progress));
        }

        return await Dispatcher.UIThread.InvokeAsync(() => !_pageLifetime.IsCancellationRequested &&
            (_session ?? this)._host?.UpdateToast(key, message, duration, progress) == true,
            DispatcherPriority.Normal, cancellationToken);
    }

    Task<OverlayResult<TResult>> IDialogService.ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken) =>
        ShowAsync(input, contentFactory, static (host, presentation) => host.ShowDialog(presentation),
            null, cancellationToken, canGuardDismissal: true);

    Task<OverlayResult<TResult>> IModalService.ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, ModalPresentation presentation,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        if (presentation is ModalPresentation.Fixed fixedPresentation)
        {
            return fixedPresentation.Placement == ModalPlacement.BottomSheet
                ? ((IBottomSheetService)this).ShowAsync(input, contentFactory, cancellationToken)
                : ((IDialogService)this).ShowAsync(input, contentFactory, cancellationToken);
        }

        if (presentation is ModalPresentation.AnchoredAdaptive anchored)
        {
            if (string.IsNullOrWhiteSpace(anchored.Anchor.Value) || !double.IsFinite(anchored.WideMinWidth) ||
                anchored.WideMinWidth <= 0 || !Enum.IsDefined(anchored.Fallback))
            {
                throw new ArgumentOutOfRangeException(nameof(presentation));
            }

            return ShowAsync(input, contentFactory, (host, overlay) =>
            {
                overlay.AnchoredPresentation = anchored;
                host.ShowDialog(overlay);
            }, null, cancellationToken, canGuardDismissal: true, canFailAfterShow: true);
        }

        var adaptive = (ModalPresentation.Adaptive)presentation;
        if (!double.IsFinite(adaptive.WideMinWidth) || adaptive.WideMinWidth <= 0 ||
            !Enum.IsDefined(adaptive.Narrow) || !Enum.IsDefined(adaptive.Wide))
        {
            throw new ArgumentOutOfRangeException(nameof(presentation));
        }

        return ShowAsync(input, contentFactory, (host, overlay) =>
        {
            overlay.AdaptivePresentation = adaptive;
            host.ShowDialog(overlay);
        }, null, cancellationToken, canGuardDismissal: true);
    }

    Task<OverlayResult<TResult>> IBottomSheetService.ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken) =>
        ShowAsync(input, contentFactory, static (host, presentation) => host.ShowBottomSheet(presentation),
            null, cancellationToken, canGuardDismissal: true);

    Task<OverlayResult<TResult>> IBottomSheetService.ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, BottomSheetDetents detents,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(detents);
        return ShowAsync(input, contentFactory, (host, presentation) =>
        {
            presentation.Detents = detents;
            presentation.DetentIndex = detents.InitialIndex;
            host.ShowBottomSheet(presentation);
        }, null, cancellationToken, canGuardDismissal: true);
    }

    async Task<bool> IBottomSheetService.SetDetentAsync(int index, CancellationToken cancellationToken) =>
        await Dispatcher.UIThread.InvokeAsync(() => !_pageLifetime.IsCancellationRequested &&
            (_session ?? this)._host?.SetBottomSheetDetent(index) == true,
            DispatcherPriority.Normal, cancellationToken);

    Task<OverlayResult<TResult>> IToastService.ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, TimeSpan? duration,
        CancellationToken cancellationToken) =>
        ShowAsync(input, contentFactory,
            static (host, presentation) => host.ShowToast(presentation, isInteractive: true),
            duration, cancellationToken);

    Task<OverlayDismissal> IToastService.ShowAt(string message, Point position, TimeSpan? duration,
        CancellationToken cancellationToken) => ShowTextAtAsync(message, position, null, duration, cancellationToken);

    Task<OverlayDismissal> IToastService.ShowAt(ToastKey key, string message, Point position, TimeSpan? duration,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Value, nameof(key));
        return ShowTextAtAsync(message, position, key, duration, cancellationToken);
    }

    Task<OverlayResult<TResult>> IToastService.ShowAtAsync<TInput, TResult>(Point position, TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, TimeSpan? duration, CancellationToken cancellationToken)
    {
        ValidateToastPosition(position);
        return ShowAsync(input, contentFactory, (host, presentation) =>
        {
            presentation.RequestedToastPosition = position;
            host.ShowToast(presentation, isInteractive: true);
        }, duration, cancellationToken);
    }

    private async Task<OverlayDismissal> ShowTextAtAsync(string message, Point position, ToastKey? key,
        TimeSpan? duration, CancellationToken cancellationToken)
    {
        ValidateToastPosition(position);
        var result = await ShowAsync<string, bool>(message, static context => context.Input, (host, presentation) =>
        {
            presentation.RequestedToastPosition = position;
            if (key is { } toastKey)
            {
                host.ShowToast(presentation, toastKey);
            }
            else
            {
                host.ShowToast(presentation);
            }
        }, duration, cancellationToken, useDefaultToastDuration: true).ConfigureAwait(false);

        return ((OverlayResult<bool>.Closed)result).Reason;
    }

    private static void ValidateToastPosition(Point position)
    {
        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y))
        {
            throw new ArgumentOutOfRangeException(nameof(position));
        }
    }

    Task<OverlayResult<TResult>> IPopupService.ShowAsync<TInput, TResult>(PopupAnchorId anchor, TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken) =>
        ShowAsync(input, contentFactory, (host, presentation) => host.ShowPopup(anchor, presentation),
            null, cancellationToken);

    private async Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(
        TInput input, Func<OverlayContext<TInput, TResult>, object> contentFactory,
        Action<AppShellOverlayHost, OverlayPresentation> show,
        TimeSpan? duration, CancellationToken cancellationToken, bool useDefaultToastDuration = false,
        bool canGuardDismissal = false, bool canFailAfterShow = false)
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
        var toastDuration = usePolicyDefault ? DefaultToastDuration : duration;
        var session = _session ?? this;
        return await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            if (_pageLifetime.IsCancellationRequested)
            {
                return new OverlayResult<TResult>.Closed(OverlayDismissal.OwnerClosed);
            }

            var host = session._host;
            if (host is null)
            {
                return new OverlayResult<TResult>.Closed(OverlayDismissal.HostClosed);
            }

            var completion = new TaskCompletionSource<OverlayResult<TResult>>(TaskCreationOptions.RunContinuationsAsynchronously);
            OverlayPresentation? presentation = null;
            var finished = false;

            void Finish(OverlayResult<TResult> result) => End(result, null);

            void End(OverlayResult<TResult>? result, Exception? failure)
            {
                if (!Dispatcher.UIThread.CheckAccess())
                {
                    Dispatcher.UIThread.Post(() => End(result, failure));
                    return;
                }

                if (finished)
                {
                    return;
                }

                finished = true;
                var previousHost = host;
                host = null;
                var current = presentation;
                presentation = null;
                try
                {
                    if (current is not null)
                    {
                        current.IsClosed = true;
                        var guard = current.DismissalGuard;
                        current.DismissalGuard = null;
                        try
                        {
                            guard?.Dispose();
                        }
                        finally
                        {
                            current.ToastLifetime?.Dispose();
                            previousHost?.RemovePresentation(current);
                        }
                    }

                    if (failure is null)
                    {
                        completion.TrySetResult(result!);
                    }
                    else
                    {
                        completion.TrySetException(failure);
                    }
                }
                catch (Exception exception)
                {
                    completion.TrySetException(exception);
                }
            }

            using var registration = cancellationToken.Register(() =>
                Finish(new OverlayResult<TResult>.Closed(OverlayDismissal.Cancelled)));
            using var ownerRegistration = _pageLifetime.Register(() =>
                Finish(new OverlayResult<TResult>.Closed(OverlayDismissal.OwnerClosed)));
            if (completion.Task.IsCompleted)
            {
                return await completion.Task;
            }

            void RequestCancellation()
            {
                if (presentation is { } current)
                {
                    current.RequestDismiss(OverlayDismissal.Cancelled);
                }
                else
                {
                    Finish(new OverlayResult<TResult>.Closed(OverlayDismissal.Cancelled));
                }
            }

            var context = new OverlayContext<TInput, TResult>(input, Finish, canGuardDismissal ? RequestCancellation : null);
            var content = contentFactory(context);
            if (cancellationToken.IsCancellationRequested)
            {
                Finish(new OverlayResult<TResult>.Closed(OverlayDismissal.Cancelled));
            }
            else if (_pageLifetime.IsCancellationRequested)
            {
                Finish(new OverlayResult<TResult>.Closed(OverlayDismissal.OwnerClosed));
            }
            else if (!ReferenceEquals(host, session._host))
            {
                Finish(new OverlayResult<TResult>.Closed(OverlayDismissal.HostClosed));
            }

            if (!completion.Task.IsCompleted)
            {
                var current = new OverlayPresentation(content,
                    reason => Finish(new OverlayResult<TResult>.Closed(reason)));
                presentation = current;
                if (canFailAfterShow)
                {
                    current.PresentationFailed = exception => End(null, exception);
                }

                if (canGuardDismissal && context.CanDismissAsync is { } guard)
                {
                    current.DismissalGuard = new ModalDismissalGuard(host!, current, guard,
                        (message, token) => ConfirmDismissalAsync(current, message, token),
                        reason => Finish(new OverlayResult<TResult>.Closed(reason)));
                }

                if (toastDuration is { } visibleFor)
                {
                    presentation.ToastLifetime = new ToastLifetime(_timeProvider, visibleFor, usePolicyDefault,
                        () => Finish(new OverlayResult<TResult>.Closed(OverlayDismissal.TimedOut)));
                }

                try
                {
                    show(host!, presentation);
                }
                catch
                {
                    Finish(new OverlayResult<TResult>.Closed(OverlayDismissal.Dismissed));
                    if (completion.Task.IsFaulted)
                    {
                        await completion.Task;
                    }

                    throw;
                }
            }

            return await completion.Task;
        }).ConfigureAwait(false);
    }
}
