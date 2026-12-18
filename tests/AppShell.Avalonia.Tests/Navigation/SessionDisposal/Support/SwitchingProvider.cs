namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal.Support;

internal sealed class SwitchingProvider : IServiceProvider
{
    private readonly IServiceProvider _provider;

    internal SwitchingProvider(IServiceProvider provider)
    {
        _provider = provider;
    }

    internal Action? Switch { get; set; }

    public object? GetService(Type serviceType)
    {
        var change = Switch;
        Switch = null;
        change?.Invoke();
        return _provider.GetService(serviceType);
    }
}
