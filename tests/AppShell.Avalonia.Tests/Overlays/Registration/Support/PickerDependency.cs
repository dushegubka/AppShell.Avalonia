namespace AppShell.Avalonia.Tests.Overlays.Registration.Support;

internal sealed class PickerDependency : IAsyncDisposable
{
    private readonly PickerReleaseGate? _gate;

    public PickerDependency(PickerReleaseGate? gate = null)
    {
        _gate = gate;
    }

    private readonly TaskCompletionSource _disposed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task Disposed => _disposed.Task;
    public bool IsDisposed => Disposed.IsCompleted;

    public async ValueTask DisposeAsync()
    {
        if (_gate is { } gate)
        {
            gate.Started.TrySetResult();
            await gate.Release.Task;
        }

        _disposed.SetResult();
    }
}
