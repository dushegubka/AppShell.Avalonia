namespace AppShell.Avalonia.Overlays.Hosting;

using global::Avalonia;
using global::Avalonia.Threading;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;

internal sealed class OverlayServices : IOverlayServices, IDialogService, IToastService, IPopupService,
    IBottomSheetService, IModalService
{
    private const string OtherWindow = "The overlay host and its navigation region must belong to the same window.";
    private const string AlreadyHosted = "This navigation context already has an overlay host.";
    private readonly NavigationContext _owner;
    private readonly TimeProvider _timeProvider;
    private readonly OverlayServices? _session;
    private readonly CancellationToken _pageLifetime;
    internal static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(4);
    private TimeSpan _defaultToastDuration = DefaultDuration;
    private AppShellOverlayHost? _host;
    private bool _closed;
    private readonly object _registeredGate = new();
    private HashSet<Task>? _registeredOperations;

    public OverlayServices(NavigationContext owner, TimeProvider timeProvider)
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

    internal OverlayServices Session => _session ?? this;
    internal NavigationContext Owner => _owner;
    IDialogService IOverlayServices.Dialogs => this;
    IModalService IOverlayServices.Modals => this;
    IBottomSheetService IOverlayServices.BottomSheets => this;
    IPopupService IOverlayServices.Popups => this;
    IToastService IOverlayServices.Toasts => this;

    internal AppShellOverlayHost? Host => _host;
    internal CancellationToken PageLifetime => _pageLifetime;
    internal TimeProvider Clock => _timeProvider;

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

    internal void RefreshDismissal() => _host?.Input.RefreshDismissal();

    internal static void VerifyWindow(AppShellOverlayHost host, Visual shell)
    {
        if (TopLevel.GetTopLevel(host) is { } window && TopLevel.GetTopLevel(shell) is { } owner && window != owner)
        {
            throw new InvalidOperationException(OtherWindow);
        }
    }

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

        if (_owner.AttachedShell is { } shell)
        {
            VerifyWindow(host, shell);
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
            host.Modals.ClosePresentations();
            host.Stack.CloseToasts();
            NotifyChanged();
        }
    }

    public bool TryDismissTop() => _host?.TryDismissTop() == true;

    async Task<bool> IDialogService.ConfirmAsync(string message, CancellationToken cancellationToken)
    {
        var result = await ((IDialogService)this).ConfirmDetailedAsync(message, cancellationToken)
            .ConfigureAwait(false);
        return result is OverlayResult<bool>.Completed { Value: true };
    }

    internal async Task<bool> ConfirmDismissalAsync(OverlayPresentation owner, string message,
        CancellationToken cancellationToken)
    {
        var result = await OverlayOperation.ShowAsync<string, bool>(this, message,
            static context => new ConfirmationPrompt(context),
            (host, presentation) => host.Modals.ShowChildModal(owner, presentation, ParentModalVisibility.Hide),
            null, cancellationToken).ConfigureAwait(false);
        return result is OverlayResult<bool>.Completed { Value: true };
    }

    async Task<OverlayDismissal> IToastService.ShowAsync(
        string message, TimeSpan? duration, CancellationToken cancellationToken)
    {
        var result = await OverlayOperation.ShowAsync<string, bool>(this, message, static context => context.Input,
            static (host, presentation) => host.Stack.ShowToast(presentation), duration,
            cancellationToken, useDefaultToastDuration: true).ConfigureAwait(false);
        return ((OverlayResult<bool>.Closed)result).Reason;
    }

    async Task<OverlayDismissal> IToastService.ShowAsync(
        ToastKey key, string message, TimeSpan? duration, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Value, nameof(key));
        var result = await OverlayOperation.ShowAsync<string, bool>(this, message, static context => context.Input,
            (host, presentation) => host.Stack.ShowToast(presentation, key), duration,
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
                                                           (_session ?? this)._host?.Stack.UpdateToast(key, message,
                                                               duration, progress) == true,
            DispatcherPriority.Normal, cancellationToken);
    }

    Task<OverlayResult<TResult>> IDialogService.ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken) =>
        OverlayOperation.ShowAsync(this, input, contentFactory,
            static (host, presentation) => host.Modals.ShowDialog(presentation),
            null, cancellationToken, canGuardDismissal: true);

    Task<OverlayResult<TResult>> IModalService.ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, ModalPresentation presentation,
        CancellationToken cancellationToken)
    {
        ValidateModalPresentation(presentation);
        return ShowModalAsync(input, contentFactory, presentation, cancellationToken);
    }

    Task<OverlayResult<TResult>> IBottomSheetService.ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken) =>
        OverlayOperation.ShowAsync(this, input, contentFactory,
            static (host, presentation) => host.Modals.ShowBottomSheet(presentation),
            null, cancellationToken, canGuardDismissal: true);

    Task<OverlayResult<TResult>> IBottomSheetService.ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, BottomSheetDetents detents,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(detents);
        return OverlayOperation.ShowAsync(this, input, contentFactory, (host, presentation) =>
        {
            presentation.Detents = detents;
            presentation.DetentIndex = detents.InitialIndex;
            host.Modals.ShowBottomSheet(presentation);
        }, null, cancellationToken, canGuardDismissal: true);
    }

    Task<bool> IBottomSheetService.TrySetCurrentDetentAsync(int index, CancellationToken cancellationToken) =>
        TrySetDetentAsync(null, index, cancellationToken);

    internal async Task<bool> TrySetDetentAsync(OverlayPresentation? expected, int index, CancellationToken token) =>
        await Dispatcher.UIThread.InvokeAsync(() => !_pageLifetime.IsCancellationRequested &&
                                                    Session.Host is { } host &&
                                                    (expected is null || ReferenceEquals(expected, host.BottomSheet)) &&
                                                    host.Resize.SetBottomSheetDetent(index), DispatcherPriority.Normal,
            token);

    Task<OverlayResult<TResult>> IToastService.ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, TimeSpan? duration,
        CancellationToken cancellationToken) =>
        OverlayOperation.ShowAsync(this, input, contentFactory,
            static (host, presentation) => host.Stack.ShowToast(presentation, isInteractive: true),
            duration, cancellationToken);

    Task<OverlayDismissal> IToastService.ShowAtAsync(Point position, string message, TimeSpan? duration,
        CancellationToken cancellationToken) => ShowTextAtAsync(message, position, null, duration, cancellationToken);

    Task<OverlayDismissal> IToastService.ShowAtAsync(Point position, ToastKey key, string message, TimeSpan? duration,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key.Value, nameof(key));
        return ShowTextAtAsync(message, position, key, duration, cancellationToken);
    }

    Task<OverlayResult<TResult>> IToastService.ShowAtAsync<TInput, TResult>(Point position, TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, TimeSpan? duration,
        CancellationToken cancellationToken)
    {
        ValidateToastPosition(position);
        return OverlayOperation.ShowAsync(this, input, contentFactory, (host, presentation) =>
        {
            presentation.RequestedToastPosition = position;
            host.Stack.ShowToast(presentation, isInteractive: true);
        }, duration, cancellationToken);
    }

    private async Task<OverlayDismissal> ShowTextAtAsync(string message, Point position, ToastKey? key,
        TimeSpan? duration, CancellationToken cancellationToken)
    {
        ValidateToastPosition(position);
        var result = await OverlayOperation.ShowAsync<string, bool>(this, message, static context => context.Input,
            (host, presentation) =>
            {
                presentation.RequestedToastPosition = position;
                if (key is { } toastKey)
                {
                    host.Stack.ShowToast(presentation, toastKey);
                }
                else
                {
                    host.Stack.ShowToast(presentation);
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
        OverlayOperation.ShowAsync(this, input, contentFactory,
            (host, presentation) => host.Popups.ShowPopup(anchor, presentation),
            null, cancellationToken, canGuardDismissal: true, canFailAfterShow: true);

    internal Task WhenRegisteredOverlaysReleasedAsync()
    {
        lock (_registeredGate)
        {
            return _registeredOperations is { Count: > 0 } pending ? Task.WhenAll(pending) : Task.CompletedTask;
        }
    }

    internal bool TryBeginRegisteredOverlay(Task operation)
    {
        lock (_registeredGate)
        {
            if (_closed)
            {
                return false;
            }

            (_registeredOperations ??= []).Add(operation);
            return true;
        }
    }

    internal void EndRegisteredOverlay(TaskCompletionSource release)
    {
        lock (_registeredGate)
        {
            _registeredOperations!.Remove(release.Task);
            release.TrySetResult();
        }
    }

    Task<OverlayResult<TResult>> IDialogService.ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target,
        TInput input, CancellationToken cancellationToken) =>
        RegisteredOverlay.ShowAsync(this, target,
            factory => ((IDialogService)this).ShowAsync(input, factory, cancellationToken));

    Task<OverlayResult<TResult>> IModalService.ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target,
        TInput input, ModalPresentation presentation, CancellationToken cancellationToken) =>
        RegisteredOverlay.ShowAsync(this, target,
            factory => ((IModalService)this).ShowAsync(input, factory, presentation, cancellationToken));

    Task<OverlayResult<TResult>> IBottomSheetService.ShowAsync<TInput, TResult>(
        ShellOverlayTarget<TInput, TResult> target,
        TInput input, BottomSheetDetents? detents, CancellationToken cancellationToken) =>
        RegisteredOverlay.ShowAsync(this, target, factory => detents is null
            ? ((IBottomSheetService)this).ShowAsync(input, factory, cancellationToken)
            : ((IBottomSheetService)this).ShowAsync(input, factory, detents, cancellationToken));

    Task<OverlayResult<TResult>> IPopupService.ShowAsync<TInput, TResult>(PopupAnchorId anchor,
        ShellOverlayTarget<TInput, TResult> target, TInput input, CancellationToken cancellationToken) =>
        RegisteredOverlay.ShowAsync(this, target,
            factory => ((IPopupService)this).ShowAsync(anchor, input, factory, cancellationToken));

    Task<OverlayResult<TResult>> IToastService.ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target,
        TInput input, TimeSpan? duration, CancellationToken cancellationToken) =>
        RegisteredOverlay.ShowAsync(this, target,
            factory => ((IToastService)this).ShowAsync(input, factory, duration, cancellationToken));

    Task<OverlayResult<TResult>> IToastService.ShowAtAsync<TInput, TResult>(Point position,
        ShellOverlayTarget<TInput, TResult> target, TInput input, TimeSpan? duration,
        CancellationToken cancellationToken) =>
        RegisteredOverlay.ShowAsync(this, target, factory => ((IToastService)this).ShowAtAsync(position, input,
            factory, duration, cancellationToken));

    internal Task<OverlayResult<TResult>> ShowChildAsync<TInput, TResult>(
        OverlayPresentation owner, ShellOverlayTarget<TInput, TResult> target, TInput input,
        ModalPresentation presentation, ParentModalVisibility parentVisibility, CancellationToken cancellationToken)
    {
        ValidateModalPresentation(presentation);
        var nested = new NestedModalRequest(owner, parentVisibility, presentation == ModalPresentation.Dialog);
        return RegisteredOverlay.ShowAsync(this, target, factory =>
            ShowModalAsync(input, factory, presentation, cancellationToken, nested));
    }

    private Task<OverlayResult<TResult>> ShowModalAsync<TInput, TResult>(
        TInput input, Func<OverlayContext<TInput, TResult>, object> contentFactory,
        ModalPresentation presentation, CancellationToken cancellationToken, NestedModalRequest? nested = null)
    {
        if (nested is null && presentation is ModalPresentation.Fixed fixedPresentation)
        {
            return fixedPresentation.Placement == ModalPlacement.BottomSheet
                ? ((IBottomSheetService)this).ShowAsync(input, contentFactory, cancellationToken)
                : ((IDialogService)this).ShowAsync(input, contentFactory, cancellationToken);
        }

        var anchored = presentation as ModalPresentation.AnchoredAdaptive;
        var adaptive = presentation as ModalPresentation.Adaptive;
        var isBottomSheet = presentation is ModalPresentation.Fixed { Placement: ModalPlacement.BottomSheet };

        return OverlayOperation.ShowAsync(this, input, contentFactory, (host, overlay) =>
        {
            overlay.AnchoredPresentation = anchored;
            overlay.AdaptivePresentation = adaptive;
            if (nested is { } child)
            {
                host.Modals.ShowChildModal(child.Owner, overlay, child.ParentVisibility, isBottomSheet);
            }
            else
            {
                host.Modals.ShowDialog(overlay);
            }
        }, null, cancellationToken, canGuardDismissal: true, canFailAfterShow: anchored is not null, nested: nested);
    }

    internal static void ValidateModalPresentation(ModalPresentation presentation)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        switch (presentation)
        {
            case ModalPresentation.AnchoredAdaptive anchored when
                string.IsNullOrWhiteSpace(anchored.Anchor.Value) || !double.IsFinite(anchored.WideMinWidth) ||
                anchored.WideMinWidth <= 0 || !Enum.IsDefined(anchored.Fallback):
            case ModalPresentation.Adaptive adaptive when
                !double.IsFinite(adaptive.WideMinWidth) || adaptive.WideMinWidth <= 0 ||
                !Enum.IsDefined(adaptive.Narrow) || !Enum.IsDefined(adaptive.Wide):
                throw new ArgumentOutOfRangeException(nameof(presentation));
        }
    }
}
