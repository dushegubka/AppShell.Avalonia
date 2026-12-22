namespace AppShell.Avalonia.Dispatch.ViewModels.Review;

public sealed record StopChange
{
    public required string Station { get; init; }
    public required string Before { get; init; }
    public required string After { get; init; }
    public required string Difference { get; init; }
}
