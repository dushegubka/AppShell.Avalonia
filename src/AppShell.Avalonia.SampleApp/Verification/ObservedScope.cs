namespace AppShell.Avalonia.SampleApp.Verification;

internal sealed class ObservedScope : IAsyncDisposable
{
    public int Disposals { get; private set; }

    public async ValueTask DisposeAsync()
    {
        await Task.Yield();
        Disposals++;
    }
}
