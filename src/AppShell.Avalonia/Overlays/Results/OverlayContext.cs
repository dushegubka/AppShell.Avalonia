namespace AppShell.Avalonia.Overlays.Results;

using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Registration;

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
        ParentModalVisibility parentVisibility = ParentModalVisibility.Hide,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(presentation);
        if (!Enum.IsDefined(parentVisibility))
        {
            throw new ArgumentOutOfRangeException(nameof(parentVisibility));
        }

        return Volatile.Read(ref _modalOwner) is { ModalServices: { } services } owner
            ? services.ShowChildAsync(owner, target, input, presentation, parentVisibility, cancellationToken)
            : Task.FromResult<OverlayResult<TChildResult>>(
                new OverlayResult<TChildResult>.Closed(OverlayDismissal.OwnerClosed));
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
