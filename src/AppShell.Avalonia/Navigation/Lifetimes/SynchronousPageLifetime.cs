namespace AppShell.Avalonia.Navigation.Lifetimes;

internal sealed class SynchronousPageLifetime : IAsyncDisposable
{
    private readonly IDisposable _page;

    public SynchronousPageLifetime(IDisposable page)
    {
        _page = page;
    }

    public ValueTask DisposeAsync()
    {
        _page.Dispose();
        return ValueTask.CompletedTask;
    }
}
