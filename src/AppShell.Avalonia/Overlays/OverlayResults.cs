namespace AppShell.Avalonia.Overlays;

using System.Runtime.CompilerServices;

using global::Avalonia;

public enum ToastCorner
{
    BottomRight,
    BottomLeft,
    TopRight,
    TopLeft
}

public enum OverlayDismissal
{
    Cancelled,
    Dismissed,
    TimedOut,
    HostClosed,
    AnchorUnavailable,
    Replaced,
    DismissedByPolicy,
    PolicyFailed,
    OwnerClosed,
    OwnerInactive,
    UnsupportedPresentation
}

public abstract record OverlayResult<TResult>
{
    private OverlayResult()
    {
    }

    public sealed record Completed(TResult Value) : OverlayResult<TResult>;
    public sealed record Closed(OverlayDismissal Reason) : OverlayResult<TResult>;
}

public readonly record struct PopupAnchorId(string Value);
public readonly record struct ToastKey(string Value);

/// <summary>Controls whether a parent dialog is rendered behind its active child.</summary>
public enum ParentModalVisibility
{
    Hide,
    KeepVisible
}

public sealed class OverlayContext<TInput, TResult>
{
    private readonly Action<OverlayResult<TResult>> _finish;
    private readonly Action? _requestCancellation;
    private OverlayPresentation? _modalOwner;

    internal OverlayContext(TInput input, Action<OverlayResult<TResult>> finish, Action? requestCancellation = null)
    {
        Input = input;
        _finish = finish;
        _requestCancellation = requestCancellation;
    }

    public TInput Input { get; }

    /// <summary>
    /// Set when creating content for a dialog or BottomSheet to approve user dismissal.
    /// Completing the form or ending its owner lifetime does not require approval.
    /// </summary>
    public Func<OverlayDismissRequest, ValueTask<bool>>? CanDismissAsync { get; set; }

    /// <summary>Opens a registered form as a child of the active modal and waits for its result.</summary>
    /// <remarks>Keeping the parent visible requires two fixed dialogs and a host template with a parent presenter.</remarks>
    public Task<OverlayResult<TChildResult>> ShowChildAsync<TChildInput, TChildResult>(
        ShellOverlayTarget<TChildInput, TChildResult> target, TChildInput input, ModalPresentation presentation,
        ParentModalVisibility parentVisibility = ParentModalVisibility.Hide, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(presentation);
        if (!Enum.IsDefined(parentVisibility))
        {
            throw new ArgumentOutOfRangeException(nameof(parentVisibility));
        }

        return Volatile.Read(ref _modalOwner) is { ModalServices: { } services } owner
            ? services.ShowChildAsync(owner, target, input, presentation, parentVisibility, cancellationToken)
            : Task.FromResult<OverlayResult<TChildResult>>(new OverlayResult<TChildResult>.Closed(OverlayDismissal.OwnerClosed));
    }

    internal void SetModalOwner(OverlayPresentation? owner) => Volatile.Write(ref _modalOwner, owner);

    public void Complete(TResult result) => _finish(new OverlayResult<TResult>.Completed(result));

    public void Cancel()
    {
        if (_requestCancellation is { } request)
        {
            request();
        }
        else
        {
            _finish(new OverlayResult<TResult>.Closed(OverlayDismissal.Cancelled));
        }
    }
}

public interface IDialogService
{
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target, TInput input,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
    Task<bool> ConfirmAsync(string message, CancellationToken cancellationToken = default);
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken = default);
}

public enum ModalPlacement
{
    Dialog,
    BottomSheet
}

public abstract record ModalPresentation
{
    private ModalPresentation()
    {
    }

    public static ModalPresentation Dialog { get; } = new Fixed(ModalPlacement.Dialog);
    public static ModalPresentation BottomSheet { get; } = new Fixed(ModalPlacement.BottomSheet);

    /// <summary>Chooses a presentation on each side of a host width breakpoint.</summary>
    public sealed record Adaptive(double WideMinWidth, ModalPlacement Narrow, ModalPlacement Wide) : ModalPresentation;

    /// <summary>
    /// Uses an anchored popup on wide hosts and the selected fallback on narrow hosts.
    /// FallbackOnAnchorLoss also allows an unavailable anchor to move the same form to the fallback.
    /// </summary>
    public sealed record AnchoredAdaptive(PopupAnchorId Anchor, double WideMinWidth, ModalPlacement Fallback,
        bool FallbackOnAnchorLoss = false) : ModalPresentation;

    internal sealed record Fixed(ModalPlacement Placement) : ModalPresentation;
}

public interface IModalService
{
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target, TInput input,
        ModalPresentation presentation, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, ModalPresentation presentation,
        CancellationToken cancellationToken = default);
}

public interface IBottomSheetService
{
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target, TInput input,
        BottomSheetDetents? detents = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken = default);

    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, BottomSheetDetents detents,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    /// <summary>Selects a configured height on the currently visible bottom sheet.</summary>
    Task<bool> SetDetentAsync(int index, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();
}

public interface IToastService
{
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(ShellOverlayTarget<TInput, TResult> target, TInput input,
        TimeSpan? duration = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAtAsync<TInput, TResult>(Point position, ShellOverlayTarget<TInput, TResult> target,
        TInput input, TimeSpan? duration = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    Task<OverlayDismissal> Show(string message, TimeSpan? duration = null, CancellationToken cancellationToken = default);
    Task<OverlayDismissal> Show(ToastKey key, string message, TimeSpan? duration = null,
        CancellationToken cancellationToken = default);

    /// <summary>Updates a visible or queued keyed toast. A supplied duration replaces its remaining visible time.</summary>
    /// <param name="key">The key of the toast in this session.</param>
    /// <param name="message">The new text.</param>
    /// <param name="duration">An optional replacement for the remaining visible time.</param>
    /// <param name="progress">A fraction from zero to one. Null hides progress.</param>
    /// <param name="cancellationToken">Cancels the pending update.</param>
    Task<bool> UpdateAsync(ToastKey key, string message, TimeSpan? duration = null, double? progress = null,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, TimeSpan? duration = null,
        CancellationToken cancellationToken = default);

    /// <summary>Positions a toast from the overlay host's top-left safe-area corner in layout units.</summary>
    Task<OverlayDismissal> ShowAt(string message, Point position, TimeSpan? duration = null,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    Task<OverlayDismissal> ShowAt(ToastKey key, string message, Point position, TimeSpan? duration = null,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();

    Task<OverlayResult<TResult>> ShowAtAsync<TInput, TResult>(Point position, TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, TimeSpan? duration = null,
        CancellationToken cancellationToken = default) => throw new NotSupportedException();
}

public interface IPopupService
{
    [OverloadResolutionPriority(-1)]
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(PopupAnchorId anchor, ShellOverlayTarget<TInput, TResult> target,
        TInput input, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(PopupAnchorId anchor, TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken = default);
}
