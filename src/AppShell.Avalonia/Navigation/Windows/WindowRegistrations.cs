namespace AppShell.Avalonia.Navigation.Windows;

using Microsoft.Extensions.DependencyInjection;

/// <summary>A window type cannot be shared as a singleton, even if a later registration overrides it.</summary>
internal sealed class WindowRegistrations
{
    private const string SingletonWindow = "A shell window must use a scoped or transient DI registration.";
    private readonly IServiceCollection _registrations;

    internal WindowRegistrations(IServiceCollection registrations)
    {
        _registrations = registrations;
    }

    internal void Validate<TWindow>() => Validate<TWindow>(_registrations);

    internal static void Validate<TWindow>(IServiceCollection services)
    {
        if (services.Any(static descriptor => !descriptor.IsKeyedService &&
                                              descriptor.ServiceType == typeof(TWindow) &&
                                              descriptor.Lifetime == ServiceLifetime.Singleton))
        {
            throw new InvalidOperationException(SingletonWindow);
        }
    }
}
