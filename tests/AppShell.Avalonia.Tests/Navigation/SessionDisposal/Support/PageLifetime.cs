namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal.Support;

internal sealed class PageLifetime : IAsyncDisposable
{
    public bool Released { get; private set; }

    public ValueTask DisposeAsync()
    {
        Released = true;
        return ValueTask.CompletedTask;
    }
}
