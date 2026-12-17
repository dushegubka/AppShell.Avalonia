namespace AppShell.Avalonia.Tests.Overlays.Registration;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;
using Microsoft.Extensions.DependencyInjection;

public sealed class OverlaySessionTests
{
    [AvaloniaFact]
    public async Task DialogScope_UsesWindowSessionUntilClosedWithoutOwningIt()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(5);
        var ready = new TaskCompletionSource<OverlayContext<int, bool>>(TaskCreationOptions
            .RunContinuationsAsynchronously);
        await using var services = new ServiceCollection().AddAppShell()
            .AddAppShellOverlay<AppShellSession, Border, int, bool>((provider, session) =>
            {
                ready.SetResult(provider.GetRequiredService<OverlayContext<int, bool>>());
                return new Border { DataContext = session };
            }).BuildServiceProvider(validateScopes: true);
        await using var window = new GeneratedOverlayFixture(services, withNavigation: true);
        var target = new ShellOverlayTarget<int, bool>(typeof(Border));

        // Act
        var shown = window.Session.Dialogs.ShowAsync(target, 42);
        var context = await ready.Task.WaitAsync(timeout);
        var content = window.Host.Dialog!.Content.Should().BeOfType<Border>().Which;
        var owner = content.DataContext.Should().BeOfType<AppShellSession>().Which;
        context.Complete(true);
        await shown.WaitAsync(timeout);

        // Assert
        owner.Navigation.Should().BeSameAs(window.Session.Navigation);
        var next = await window.Session.Navigation.PushAsync(new ShellPageRequest("after")).WaitAsync(timeout);
        next.Should().Be(NavigationResult.Completed);
    }
}
