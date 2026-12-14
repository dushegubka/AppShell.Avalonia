namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal.Support;

internal sealed class PendingRelease : IAsyncDisposable
{
    internal TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource Finish { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal int Calls { get; private set; }

    public ValueTask DisposeAsync()
    {
        Calls++;
        Started.TrySetResult();
        return new ValueTask(Finish.Task);
    }
}
