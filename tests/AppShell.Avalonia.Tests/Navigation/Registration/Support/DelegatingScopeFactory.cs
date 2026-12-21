namespace AppShell.Avalonia.Tests.Navigation.Registration.Support;

using Microsoft.Extensions.DependencyInjection;

internal sealed class DelegatingScopeFactory : IServiceScopeFactory
{
    private readonly IServiceScopeFactory _factory;

    internal DelegatingScopeFactory(IServiceScopeFactory factory)
    {
        _factory = factory;
    }

    internal int CreatedCount { get; private set; }

    public IServiceScope CreateScope()
    {
        CreatedCount++;
        return _factory.CreateScope();
    }
}
