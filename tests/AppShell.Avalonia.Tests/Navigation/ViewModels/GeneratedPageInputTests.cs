namespace AppShell.Avalonia.Tests.Navigation.ViewModels;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class GeneratedPageInputTests
{
    [AvaloniaFact]
    public async Task GeneratedInput_IsInjectedIntoTheViewModelInItsOwnScope()
    {
        await using var services =
            new ServiceCollection().AddAppShellPages().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);

        var opened = await window.Navigation.PushAsync(AppShellPages.FlightStatus, 422);

        opened.Should().Be(NavigationResult.Completed);
        var page = window.Section.CurrentPage.Should().BeOfType<FlightStatusPage>().Which;
        var model = page.DataContext.Should().BeOfType<FlightStatusViewModel>().Which;
        model.FlightNumber.Should().Be(422);
        model.Navigation.Should().BeSameAs(window.Navigation);
        model.IsDisposed.Should().BeFalse();

        (await window.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await window.Session.WhenPagesReleasedAsync();

        model.IsDisposed.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task GeneratedResults_AreAddressedToEachOpeningAndBackClosesOnlyItsOwnResult()
    {
        await using var services =
            new ServiceCollection().AddAppShellPages().BuildServiceProvider(validateScopes: true);
        await using var first = new ShellWindow(services);
        await using var second = new ShellWindow(services);
        var firstOpening = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondOpening = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        first.Section.Pushed += (_, _) => firstOpening.TrySetResult();
        second.Section.Pushed += (_, _) => secondOpening.TrySetResult();

        var firstResult = first.Navigation.PushForResultAsync(AppShellPages.TicketScanner, "QR");
        var secondResult = second.Navigation.PushForResultAsync(AppShellPages.TicketScanner, "EAN");
        await Task.WhenAll(firstOpening.Task, secondOpening.Task).WaitAsync(TimeSpan.FromSeconds(5));

        var firstModel = first.Section.CurrentPage!.DataContext.Should().BeOfType<TicketScannerViewModel>().Which;
        var secondModel = second.Section.CurrentPage!.DataContext.Should().BeOfType<TicketScannerViewModel>().Which;
        firstModel.Format.Should().Be("QR");
        secondModel.Format.Should().Be("EAN");
        (await firstModel.AcceptAsync(123)).Should().Be(NavigationResult.Completed);
        (await firstResult).Should().Be(new ShellPageResult<int>.Completed(123));
        secondResult.IsCompleted.Should().BeFalse();

        (await second.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        (await secondResult).Should().Be(new ShellPageResult<int>.Closed(ShellPageDismissal.Dismissed));
    }

    [AvaloniaFact]
    public async Task GeneratedResultTarget_CanAlsoOpenWithoutWaitingForTheResult()
    {
        await using var services =
            new ServiceCollection().AddAppShellPages().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);

        var opened = await window.Navigation.PushAsync(AppShellPages.TicketScanner, "QR");

        opened.Should().Be(NavigationResult.Completed);
        var model = window.Section.CurrentPage!.DataContext.Should().BeOfType<TicketScannerViewModel>().Which;
        model.Format.Should().Be("QR");
        (await model.AcceptAsync(42)).Should().Be(NavigationResult.Completed);
        window.Section.NavigationStack.Should().ContainSingle();

        var reopened = await window.Navigation.PushViewModelAsync(model);
        reopened.Should().Be(NavigationResult.InputRequired);
        window.Section.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task GeneratedInput_ReportsMissingInputForAnUnqualifiedViewModelPush()
    {
        await using var services =
            new ServiceCollection().AddAppShellPages().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);

        var opened = await window.Navigation.PushViewModelAsync<FlightStatusViewModel>();

        opened.Should().Be(NavigationResult.InputRequired);
        window.Section.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task GeneratedResult_ReturnsNotOpenedWhenOpeningIsRejected()
    {
        await using var services =
            new ServiceCollection().AddAppShellPages().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        await window.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));

        var result = await window.Navigation.PushForResultAsync(AppShellPages.TicketScanner, "QR");

        result.Should().Be(new ShellPageResult<int>.NotOpened(NavigationResult.Rejected));
        window.Session.Navigation.Current.CurrentContent.Should().Be("guarded");
    }
}
