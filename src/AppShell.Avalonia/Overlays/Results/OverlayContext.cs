namespace AppShell.Avalonia.Overlays.Results;

using global::AppShell.Avalonia.Overlays.BottomSheets;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Registration;

public sealed class OverlayContext<TInput, TResult> : IDismissalGuard, IBottomSheetSession
{
    private const string UnsupportedGuard = "This presentation does not support a dismissal guard.";
    private const string LateGuard = "Configure the dismissal guard in the content factory before presentation.";
    private Func<OverlayDismissRequest, ValueTask<bool>>? _guard;
    private readonly bool _canGuardDismissal;
    private OverlayCompletion<TResult>? _completion;
    private OverlayPresentation? _modalOwner;

    internal OverlayContext(TInput input, OverlayCompletion<TResult> completion, bool canGuardDismissal)
    {
        Input = input;
        _completion = completion;
        _canGuardDismissal = canGuardDismissal;
    }

    public TInput Input { get; }
    internal Type? RegisteredViewType { get; set; }
    internal Action? OnPresented { private get; set; }

    /// <summary>Available when creating a dialog, popup or sheet. Toasts do not support guarded dismissal.</summary>
    public IDismissalGuard? Dismissal => _canGuardDismissal && _completion is not null ? this : null;

    /// <summary>Only the currently presented bottom sheet can change its own detent.</summary>
    public IBottomSheetSession? BottomSheet =>
        Volatile.Read(ref _modalOwner) is { IsClosed: false } owner &&
        ReferenceEquals(owner.Modal.Services?.Session.Host?.BottomSheet, owner)
            ? this
            : null;

    Func<OverlayDismissRequest, ValueTask<bool>>? IDismissalGuard.CanDismissAsync
    {
        get => _guard;
        set
        {
            if (!_canGuardDismissal)
            {
                throw new InvalidOperationException(UnsupportedGuard);
            }

            if (_completion is null || _modalOwner is not null)
            {
                throw new InvalidOperationException(LateGuard);
            }

            _guard = value;
        }
    }

    Task<bool> IBottomSheetSession.TrySetDetentAsync(int index, CancellationToken cancellationToken) =>
        Volatile.Read(ref _modalOwner) is { Modal.Services: { } services } owner
            ? services.TrySetDetentAsync(owner, index, cancellationToken)
            : Task.FromResult(false);

    /// <summary>Open a child form without registering its view or using a service provider.</summary>
    public Task<OverlayResult<TChildResult>> ShowChildAsync<TChildInput, TChildResult>(
        TChildInput input, Func<OverlayContext<TChildInput, TChildResult>, object> contentFactory,
        CancellationToken cancellationToken = default) =>
        ShowChildAsync(input, contentFactory, DefaultPresentation, ParentModalVisibility.Hide, cancellationToken);

    private ModalPresentation DefaultPresentation =>
        Volatile.Read(ref _modalOwner)?.Modal.Services?.DefaultPresentation ?? ModalPresentation.Dialog;

    /// <summary>Present an unregistered child and restore its parent after dismissal.</summary>
    public Task<OverlayResult<TChildResult>> ShowChildAsync<TChildInput, TChildResult>(
        TChildInput input, Func<OverlayContext<TChildInput, TChildResult>, object> contentFactory,
        ModalPresentation presentation, CancellationToken cancellationToken = default) =>
        ShowChildAsync(input, contentFactory, presentation, ParentModalVisibility.Hide, cancellationToken);

    /// <summary>Keeping the parent visible requires two fixed dialogs and a parent presenter in the host.</summary>
    public Task<OverlayResult<TChildResult>> ShowChildAsync<TChildInput, TChildResult>(
        TChildInput input, Func<OverlayContext<TChildInput, TChildResult>, object> contentFactory,
        ModalPresentation presentation, ParentModalVisibility parentVisibility,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contentFactory);
        ValidateChild(presentation, parentVisibility);

        return Volatile.Read(ref _modalOwner) is { Modal.Services: { } services } owner
            ? ModalRequest.ShowAsync(services, input, contentFactory, presentation, cancellationToken,
                new NestedModalRequest(owner, parentVisibility, presentation == ModalPresentation.Dialog))
            : Task.FromResult<OverlayResult<TChildResult>>(
                new OverlayResult<TChildResult>.Closed(OverlayDismissal.OwnerClosed));
    }

    /// <summary>Use this window's presentation rule for the parent and child. Falls back to the session policy and hides its parent.</summary>
    public Task<OverlayResult<TChildResult>> ShowChildAsync<TChildInput, TChildResult>(
        ShellOverlayTarget<TChildInput, TChildResult> target, TChildInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        var owner = Volatile.Read(ref _modalOwner);
        var rule = RegisteredViewType is { } parent
            ? owner?.Modal.Services?.Owner.WindowSession.Configuration.Forms.Resolve(parent, target.ViewType)
            : null;
        return ShowChildAsync(target, input, rule?.Presentation ?? DefaultPresentation,
            rule?.Visibility ?? ParentModalVisibility.Hide, cancellationToken);
    }

    /// <summary>Opens a registered form as a child of the active modal and waits for its result.</summary>
    /// <remarks>Keeping the parent visible requires two fixed dialogs and a host template with a parent presenter.</remarks>
    public Task<OverlayResult<TChildResult>> ShowChildAsync<TChildInput, TChildResult>(
        ShellOverlayTarget<TChildInput, TChildResult> target, TChildInput input, ModalPresentation presentation,
        ParentModalVisibility parentVisibility = ParentModalVisibility.Hide,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ValidateChild(presentation, parentVisibility);

        return Volatile.Read(ref _modalOwner) is { Modal.Services: { } services } owner
            ? services.ShowChildAsync(owner, target, input, presentation, parentVisibility, cancellationToken)
            : Task.FromResult<OverlayResult<TChildResult>>(
                new OverlayResult<TChildResult>.Closed(OverlayDismissal.OwnerClosed));
    }

    private static void ValidateChild(ModalPresentation presentation, ParentModalVisibility parentVisibility)
    {
        ModalRequest.Validate(presentation);
        if (!Enum.IsDefined(parentVisibility))
        {
            throw new ArgumentOutOfRangeException(nameof(parentVisibility));
        }
    }

    internal void SetModalOwner(OverlayPresentation owner)
    {
        owner.OnPresented = OnPresented;
        OnPresented = null;
        Volatile.Write(ref _modalOwner, owner);
    }

    internal void Detach()
    {
        Volatile.Write(ref _modalOwner, null);
        Volatile.Write(ref _completion, null);
        OnPresented = null;
        _guard = null;
    }

    public void Complete(TResult result) =>
        Volatile.Read(ref _completion)?.Finish(new OverlayResult<TResult>.Completed(result));

    public void Cancel()
    {
        var completion = Volatile.Read(ref _completion);
        if (_canGuardDismissal)
        {
            completion?.RequestCancellation();
        }
        else
        {
            completion?.Close(OverlayDismissal.Cancelled);
        }
    }
}
