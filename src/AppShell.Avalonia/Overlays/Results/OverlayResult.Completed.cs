namespace AppShell.Avalonia.Overlays.Results;

public abstract partial record OverlayResult<TResult>
{
    public sealed record Completed(TResult Value) : OverlayResult<TResult>;
}
