namespace AppShell.Avalonia.Tests.Overlays.Registration.Support;

internal sealed class PickerReleaseGate
{
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
