namespace AppShell.Avalonia.Overlays;

public enum OverlayDismissal
{
    Cancelled,
    Dismissed,
    TimedOut,
    HostClosed,
    AnchorUnavailable,
    Replaced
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

public sealed class OverlayContext<TInput, TResult>
{
    private readonly Action<OverlayResult<TResult>> _finish;

    internal OverlayContext(TInput input, Action<OverlayResult<TResult>> finish)
    {
        Input = input;
        _finish = finish;
    }

    public TInput Input { get; }
    public void Complete(TResult result) => _finish(new OverlayResult<TResult>.Completed(result));
    public void Cancel() => _finish(new OverlayResult<TResult>.Closed(OverlayDismissal.Cancelled));
}

public interface IDialogService
{
    Task<bool> ConfirmAsync(string message, CancellationToken cancellationToken = default);
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken = default);
}

public interface IBottomSheetService
{
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken = default);
}

public interface IToastService
{
    Task<OverlayDismissal> Show(string message, TimeSpan? duration = null, CancellationToken cancellationToken = default);
    Task<OverlayDismissal> Show(ToastKey key, string message, TimeSpan? duration = null,
        CancellationToken cancellationToken = default);
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, TimeSpan? duration = null,
        CancellationToken cancellationToken = default);
}

public interface IPopupService
{
    Task<OverlayResult<TResult>> ShowAsync<TInput, TResult>(PopupAnchorId anchor, TInput input,
        Func<OverlayContext<TInput, TResult>, object> contentFactory, CancellationToken cancellationToken = default);
}
