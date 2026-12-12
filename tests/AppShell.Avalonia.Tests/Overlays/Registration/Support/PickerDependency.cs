namespace AppShell.Avalonia.Tests.Overlays.Registration.Support;

internal sealed class PickerDependency : IAsyncDisposable
{
    private readonly PickerReleaseGate? _gate;

    public PickerDependency(PickerReleaseGate? gate = null)
    {
        _gate = gate;
    }

    public bool IsDisposed { get; private set; }

    public async ValueTask DisposeAsync()
    {
        if (_gate is { } gate)
        {
            gate.Started.TrySetResult();
            await gate.Release.Task;
        }

        IsDisposed = true;
    }
}
