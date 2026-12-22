namespace AppShell.Avalonia.Dispatch.Operations;

public interface IReviewWindows
{
    bool Available { get; }
    Task OpenAsync(CancellationToken token);
    Task DuplicateAsync(DeskState state, CancellationToken token);
}
