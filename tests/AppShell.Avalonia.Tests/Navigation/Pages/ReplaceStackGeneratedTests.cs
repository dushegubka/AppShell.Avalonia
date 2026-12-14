namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class ReplaceStackGeneratedTests
{
    [AvaloniaFact]
    public async Task ReplaceStack_GeneratedTarget_BindsInputAndReleasesOldPageScope()
    {
        // Arrange
        await using var services =
            new ServiceCollection().AddAppShellPages().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        await window.Navigation.PushAsync(AppShellPages.FlightStatus, 422);
        var first = window.Section.CurrentPage!.DataContext.Should().BeOfType<FlightStatusViewModel>().Which;

        // Act
        var result = await window.Navigation.ReplaceStackAsync(AppShellPages.FlightStatus, 501);
        await window.Session.WhenPagesReleasedAsync().WaitAsync(TimeSpan.FromSeconds(5));

        // Assert
        result.Should().Be(NavigationResult.Completed);
        window.Section.NavigationStack.Should().ContainSingle();
        first.IsDisposed.Should().BeTrue();
        var second = window.Section.CurrentPage!.DataContext.Should().BeOfType<FlightStatusViewModel>().Which;
        second.FlightNumber.Should().Be(501);
        second.Navigation.Should().BeSameAs(window.Navigation);
        second.IsDisposed.Should().BeFalse();
    }
}
