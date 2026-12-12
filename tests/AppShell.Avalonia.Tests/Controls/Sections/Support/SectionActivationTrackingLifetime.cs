namespace AppShell.Avalonia.Tests.Controls.Sections.Support;

internal sealed class SectionActivationTrackingLifetime : IAsyncDisposable
{
    private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool Released => _released.Task.IsCompleted;
    public Task ReleasedTask => _released.Task;

    public ValueTask DisposeAsync()
    {
        _released.TrySetResult();
        return ValueTask.CompletedTask;
    }
}
