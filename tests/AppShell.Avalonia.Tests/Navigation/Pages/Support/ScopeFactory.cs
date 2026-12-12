namespace AppShell.Avalonia.Tests.Navigation.Pages.Support;

using Microsoft.Extensions.DependencyInjection;

internal sealed class ScopeFactory : IServiceScopeFactory
{
    private readonly Queue<TrackingServiceScope> _scopes;

    public ScopeFactory(params TrackingServiceScope[] scopes)
    {
        _scopes = new Queue<TrackingServiceScope>(scopes);
    }

    public int CreatedCount { get; private set; }

    public IServiceScope CreateScope()
    {
        CreatedCount++;
        return _scopes.Dequeue();
    }
}
