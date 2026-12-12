namespace AppShell.Avalonia.SampleApp.Verification;

internal sealed class DeferredPageScope : IAsyncDisposable
{
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool Released { get; private set; }
    public void AllowRelease() => _release.TrySetResult();

    public async ValueTask DisposeAsync()
    {
        await _release.Task;
        Released = true;
    }
}
