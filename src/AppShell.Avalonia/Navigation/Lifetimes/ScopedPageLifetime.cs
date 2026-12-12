namespace AppShell.Avalonia.Navigation.Lifetimes;

internal sealed class ScopedPageLifetime : IAsyncDisposable
{
    private readonly IAsyncDisposable _page;
    private readonly IAsyncDisposable _scope;

    public ScopedPageLifetime(IAsyncDisposable page, IAsyncDisposable scope)
    {
        _page = page;
        _scope = scope;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _page.DisposeAsync();
        }
        finally
        {
            await _scope.DisposeAsync();
        }
    }
}
