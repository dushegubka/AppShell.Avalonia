namespace AppShell.Avalonia.Tests.Navigation.Pages.Support;

internal sealed class PageScopeNavigationTrackingLifetime : IAsyncDisposable
{
    public bool Released { get; private set; }

    public ValueTask DisposeAsync()
    {
        Released = true;
        return ValueTask.CompletedTask;
    }
}
