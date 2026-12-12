namespace AppShell.Avalonia.Overlays.Results;

public abstract partial record OverlayResult<TResult>
{
    public sealed record Closed(OverlayDismissal Reason) : OverlayResult<TResult>;
}
