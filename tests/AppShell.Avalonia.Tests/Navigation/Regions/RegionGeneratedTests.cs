namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;
using Microsoft.Extensions.DependencyInjection;

public sealed class RegionGeneratedTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GeneratedTarget_WithOrWithoutContainer_BindsRegionAndReturnsTypedResult(bool useContainer)
    {
        // Arrange
        await using var services = useContainer
            ? new ServiceCollection().AddAppShell().BuildServiceProvider(validateScopes: true)
            : null;
        await using var owner =
            new PageScopeNavigationFixture(services, services?.GetRequiredService<IServiceScopeFactory>());
        var host = new NavigationPage { PageTransition = null };
        var reader = new NavigationRegion();
        AppShell.SetRegion(host, reader);
        ((ContentPage)owner.Section.CurrentPage!).Content = new Grid { Children = { host } };
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await reader.ReplaceStackAsync(AppShellPages.RegionMessage, 34).WaitAsync(RegionFixture.Timeout);
        var message = host.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which;
        host.Pushed += (_, _) => ready.TrySetResult();

        // Act
        var selection = message.Navigation.PushForResultAsync(AppShellPages.RegionPicker, message.Number);
        await ready.Task.WaitAsync(RegionFixture.Timeout);
        var picker = host.CurrentPage!.DataContext.Should().BeOfType<RegionPickerViewModel>().Which;
        var closed = await picker.Context.CompleteAsync("selected").WaitAsync(RegionFixture.Timeout);

        // Assert
        closed.Should().Be(NavigationResult.Completed);
        picker.Context.Input.Should().Be(34);
        (await selection.WaitAsync(RegionFixture.Timeout)).Should()
            .BeOfType<ShellPageResult<string>.Completed>().Which.Value.Should().Be("selected");
        host.CurrentPage!.DataContext.Should().BeSameAs(message);
        message.Navigation.Should().BeSameAs(reader);
        message.Released.Should().BeFalse();
        await message.Navigation.ReplaceStackAsync(AppShellPages.RegionMessage, 35).WaitAsync(RegionFixture.Timeout);
        message.Released.Should().BeTrue();
        var root = reader.Root.Should().BeAssignableTo<INavigator>().Which;
        await root.PushAsync(new ShellPageRequest("settings")).WaitAsync(RegionFixture.Timeout);
        owner.Section.StackDepth.Should().Be(2);
        host.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task GeneratedPage_ScopedDependencies_StayInOriginatingRegion()
    {
        // Arrange
        await using var services =
            new ServiceCollection().AddAppShell().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        var region = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, region);
        ((ContentPage)window.Section.CurrentPage!).Content = new Grid { Children = { host } };

        // Act
        await region.PushAsync(AppShellPages.FlightStatus, 65).WaitAsync(RegionFixture.Timeout);
        var flight = host.CurrentPage!.DataContext.Should().BeOfType<FlightStatusViewModel>().Which;
        await flight.Navigation.PushAsync(AppShellPages.RegionMessage, 66).WaitAsync(RegionFixture.Timeout);

        // Assert
        window.Section.StackDepth.Should().Be(1);
        host.StackDepth.Should().Be(2);
        host.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which.Number.Should().Be(66);
    }
}
