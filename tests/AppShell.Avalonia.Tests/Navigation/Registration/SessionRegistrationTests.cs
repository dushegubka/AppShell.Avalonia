namespace AppShell.Avalonia.Tests.Navigation.Registration;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Session;
using Microsoft.Extensions.DependencyInjection;

public sealed class SessionRegistrationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AddAppShellSession_CustomTypeOrInstance_RejectsConflictingRegistration(bool instance)
    {
        // Arrange
        IServiceCollection services = new ServiceCollection();
        await using var customSession = instance ? new AppShellSession() : null;
        var descriptor = customSession is null
            ? ServiceDescriptor.Scoped<AppShellSession, AppShellSession>()
            : ServiceDescriptor.Singleton(customSession);
        services.Add(descriptor);

        // Act
        Action register = () => services.AddAppShellSession();

        // Assert
        register.Should().Throw<InvalidOperationException>().WithMessage("*scoped factory*");
        services.Should().ContainSingle().Which.Should().BeSameAs(descriptor);
    }

    [Fact]
    public async Task ResolveNavigator_LaterSessionReplacement_ReportsConflictBeforeResolvingIt()
    {
        // Arrange
        var resolved = false;
        var services = new ServiceCollection().AddAppShellSession();
        services.Add(ServiceDescriptor.Scoped(_ =>
        {
            resolved = true;
            return new AppShellSession();
        }));
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        await using var scope = provider.CreateAsyncScope();

        // Act
        Action resolve = () => scope.ServiceProvider.GetRequiredService<INavigator>();

        // Assert
        resolve.Should().Throw<InvalidOperationException>().WithMessage("*scoped factory*");
        resolved.Should().BeFalse();
    }

    [Fact]
    public async Task RepeatedRegistration_CustomScopedFactory_PreservesProviderAndSingleOwner()
    {
        // Arrange
        var factoryCalls = 0;
        using var pageServices = new ServiceCollection().BuildServiceProvider();
        IServiceCollection services = new ServiceCollection();
        services.Add(ServiceDescriptor.Scoped(_ =>
        {
            factoryCalls++;
            return new AppShellSession { PageServices = pageServices };
        }));
        services.AddAppShellSession();
        services.AddAppShell(shell => shell.MaxPendingNavigations = 5);
        await using var provider = services.BuildServiceProvider(validateScopes: true);
        await using var scope = provider.CreateAsyncScope();

        // Act
        var session = scope.ServiceProvider.GetRequiredService<AppShellSession>();
        var navigator = scope.ServiceProvider.GetRequiredService<INavigator>();

        // Assert
        factoryCalls.Should().Be(1);
        session.PageServices.Should().BeSameAs(pageServices);
        session.MaxPendingNavigations.Should().Be(5);
        navigator.Should().BeSameAs(session.Navigation);
    }
}
