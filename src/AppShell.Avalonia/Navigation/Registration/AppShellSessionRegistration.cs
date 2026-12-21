namespace AppShell.Avalonia.Navigation.Registration;

using Microsoft.Extensions.DependencyInjection;
using Session;

internal sealed class AppShellSessionRegistration
{
    internal const string InvalidRegistration = "Register a single scoped factory for AppShellSession before " +
                                                "AddAppShellSession or AddAppShell. Use AddAppShell to configure defaults.";

    private readonly IServiceCollection _services;
    private readonly ServiceDescriptor _descriptor;

    internal AppShellSessionRegistration(IServiceCollection services, ServiceDescriptor descriptor)
    {
        _services = services;
        _descriptor = descriptor;
    }

    internal static bool IsSession(ServiceDescriptor descriptor) =>
        !descriptor.IsKeyedService && descriptor.ServiceType == typeof(AppShellSession);

    internal void Validate()
    {
        var found = false;
        foreach (var descriptor in _services)
        {
            if (!IsSession(descriptor))
            {
                continue;
            }

            if (found || !ReferenceEquals(descriptor, _descriptor))
            {
                throw new InvalidOperationException(InvalidRegistration);
            }

            found = true;
        }

        if (!found)
        {
            throw new InvalidOperationException(InvalidRegistration);
        }
    }
}
