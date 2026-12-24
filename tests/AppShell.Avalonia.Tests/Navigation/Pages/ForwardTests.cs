namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class ForwardTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(6);

    [AvaloniaFact]
    public async Task ShellForwardCommand_DisablesWhileWaitingForSectionGuardAndRecoversAfterDenial()
    {
        await using var f = new PageScopeNavigationFixture();
        f.Section.ForwardLimit = 1;
        var navigation = f.Session.Navigation;
        await navigation.PushAsync(AppShellPages.RegionMessage, 42).WaitAsync(_timeout);
        await navigation.GoBackAsync().WaitAsync(_timeout);
        var command = f.Shell.ForwardCommand;
        var availability = new List<bool>();
        command.CanExecuteChanged += (_, _) => availability.Add(command.CanExecute(null));
        command.CanExecute(null).Should().BeTrue();

        var entered = new TaskCompletionSource<PageLeaveRequest>(TaskCreationOptions.RunContinuationsAsynchronously);
        IDisposable? deferral = null;
        AppShell.SetCanLeaveCommand(f.Section.CurrentPage!, new SectionLeaveCommand(request =>
        {
            deferral = request.GetDeferral();
            entered.SetResult(request);
        }));
        var pending = navigation.SelectSectionAsync(new ShellSectionId("other"));
        var decision = await entered.Task.WaitAsync(_timeout);
        try
        {
            command.CanExecute(null).Should().BeFalse();
            command.Execute(null);
            f.Section.StackDepth.Should().Be(1);
        }
        finally
        {
            decision.Deny();
            deferral?.Dispose();
        }

        (await pending.WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
        availability.Should().Equal(false, true);
        command.CanExecute(null).Should().BeTrue();
        AppShell.SetCanLeaveCommand(f.Section.CurrentPage!, null);

        var replayed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        navigation.Changed += (_, snapshot) =>
        {
            if (!snapshot.CanGoForward && f.Section.StackDepth == 2)
            {
                replayed.TrySetResult();
            }
        };
        command.Execute(null);
        await replayed.Task.WaitAsync(_timeout);
        command.CanExecute(null).Should().BeFalse();
    }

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
        var viewModel = window.Section.CurrentPage!.DataContext.Should().BeOfType<FlightStatusViewModel>().Which;
        viewModel.Should().NotBeSameAs(original);
        viewModel.FlightNumber.Should().Be(422);
        viewModel.IsDisposed.Should().BeFalse();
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
