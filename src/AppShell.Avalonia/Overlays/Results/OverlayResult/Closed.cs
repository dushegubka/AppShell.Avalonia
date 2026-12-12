namespace AppShell.Avalonia.Overlays;

public abstract partial record OverlayResult<TResult>
{
    public sealed record Closed(OverlayDismissal Reason) : OverlayResult<TResult>;
}
