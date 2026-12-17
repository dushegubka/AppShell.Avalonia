namespace AppShell.Avalonia.Tests.Navigation.Windows.Support;

internal sealed class WindowResource : IAsyncDisposable
{
    public TaskCompletionSource Released { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int Disposals { get; private set; }

    public ValueTask DisposeAsync()
    {
        Disposals++;
        Released.TrySetResult();
        return ValueTask.CompletedTask;
    }
}
