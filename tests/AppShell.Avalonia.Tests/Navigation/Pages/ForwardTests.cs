namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class ForwardTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(6);

    [AvaloniaFact]
    public async Task Back_Forward_RecreatesPageAndScopeWithOriginalInput()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        window.Section.ForwardLimit = 2;
        var nav = window.Navigation;
        await nav.PushAsync(AppShellPages.FlightStatus, 422).WaitAsync(_timeout);
        var original = window.Section.CurrentPage!.DataContext.Should().BeOfType<FlightStatusViewModel>().Which;

        // Act
        await nav.GoBackAsync().WaitAsync(_timeout);
        await window.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        nav.CanGoForward.Should().BeTrue();
        original.IsDisposed.Should().BeTrue();
        var result = await nav.GoForwardAsync().WaitAsync(_timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        var model = window.Section.CurrentPage!.DataContext.Should().BeOfType<FlightStatusViewModel>().Which;
        model.Should().NotBeSameAs(original);
        model.FlightNumber.Should().Be(422);
        model.IsDisposed.Should().BeFalse();
        nav.CanGoForward.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Forward_AfterTwoPops_RetainsOnlyNearestSteps(int limit)
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        window.Section.ForwardLimit = limit;
        var nav = window.Navigation;
        await nav.PushAsync(AppShellPages.FlightStatus, 1).WaitAsync(_timeout);
        await nav.PushAsync(AppShellPages.FlightStatus, 2).WaitAsync(_timeout);

        // Act
        await nav.GoBackAsync().WaitAsync(_timeout);
        await nav.GoBackAsync().WaitAsync(_timeout);

        // Assert
        for (var i = 1; i <= limit; i++)
        {
            (await nav.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
            window.Section.CurrentPage!.DataContext.Should().BeOfType<FlightStatusViewModel>()
                .Which.FlightNumber.Should().Be(i);
        }

        (await nav.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.NoHistory);
    }

    [AvaloniaFact]
    public async Task Forward_CancelKeepsHistory_NewBranchClearsIt()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        window.Section.ForwardLimit = 1;
        var nav = window.Navigation;
        await nav.PushAsync(AppShellPages.FlightStatus, 1).WaitAsync(_timeout);
        await nav.GoBackAsync().WaitAsync(_timeout);

        // Act
        Func<Task> cancelled = () => nav.GoForwardAsync(new CancellationToken(true)).WaitAsync(_timeout);
        await cancelled.Should().ThrowAsync<OperationCanceledException>();
        nav.CanGoForward.Should().BeTrue();
        await nav.PushAsync(new ShellPageRequest("other")).WaitAsync(_timeout);

        // Assert
        nav.CanGoForward.Should().BeFalse();
        (await nav.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.NoHistory);
        window.Section.StackDepth.Should().Be(2);
    }
}
