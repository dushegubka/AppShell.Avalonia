namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class DuplicateNavigationResultTests
{
    [AvaloniaTheory]
    [InlineData(ShellPageDuplicatePolicy.Join)]
    [InlineData(ShellPageDuplicatePolicy.Ignore)]
    [InlineData(ShellPageDuplicatePolicy.Reject)]
    public async Task ResultPage_RepeatedDuringTransition_OnlyJoinSharesTheAnswer(ShellPageDuplicatePolicy policy)
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        var transition = new PageScopeNavigationPausedTransition();
        var options = new PageOptions
        {
            Key = new ShellPageKey(17),
            DuplicatePolicy = policy,
            Transitions = new ShellPageTransitions(transition, null)
        };
        var first = window.Navigation.PushForResultAsync(AppShellPages.TicketScanner, "QR", options);
        Task<ShellPageResult<int>> second;

        // Act
        try
        {
            await transition.Started.WaitAsync(PageScopeNavigationFixture.Timeout);
            second = window.Navigation.PushForResultAsync(AppShellPages.TicketScanner, "QR", options);
            if (policy != ShellPageDuplicatePolicy.Join)
            {
                var reason = policy == ShellPageDuplicatePolicy.Ignore
                    ? NavigationResult.Ignored
                    : NavigationResult.Rejected;
                (await second.WaitAsync(PageScopeNavigationFixture.Timeout))
                    .Should().Be(new ShellPageResult<int>.NotOpened(reason));
            }
        }
        finally
        {
            transition.Finish();
        }

        // Assert
        var viewModel = window.Section.CurrentPage!.DataContext.Should().BeOfType<TicketScannerViewModel>().Which;
        (await viewModel.AcceptAsync(81)).Should().Be(NavigationResult.Completed);
        var answer = await first.WaitAsync(PageScopeNavigationFixture.Timeout);
        answer.Should().Be(new ShellPageResult<int>.Completed(81));
        if (policy == ShellPageDuplicatePolicy.Join)
        {
            (await second.WaitAsync(PageScopeNavigationFixture.Timeout)).Should().BeSameAs(answer);
        }

        window.Section.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task RegisteredPage_RepeatedDuringTransition_CreatesOnlyOneScope()
    {
        // Arrange
        var page = new RegisteredPage(new object());
        var scope = new TrackingServiceScope(new PageProvider(page));
        var factory = new ScopeFactory(scope);
        await using var fixture = new PageScopeNavigationFixture(pageScopeFactory: factory);
        var transition = new PageScopeNavigationPausedTransition();
        var options = new PageOptions
        {
            Key = new ShellPageKey(typeof(RegisteredPage)),
            DuplicatePolicy = ShellPageDuplicatePolicy.Join,
            Transitions = new ShellPageTransitions(transition, null)
        };
        var first = fixture.Session.Navigation.PushAsync<RegisteredPage>(options);

        // Act
        Task<NavigationResult> second;
        try
        {
            await transition.Started.WaitAsync(PageScopeNavigationFixture.Timeout);
            second = fixture.Session.Navigation.PushAsync<RegisteredPage>(options);
        }
        finally
        {
            transition.Finish();
        }

        // Assert
        var results = await Task.WhenAll(first, second).WaitAsync(PageScopeNavigationFixture.Timeout);
        results.Should().OnlyContain(status => status == NavigationResult.Completed);
        factory.CreatedCount.Should().Be(1);
        fixture.Section.CurrentPage.Should().BeSameAs(page);
    }

    [AvaloniaFact]
    public async Task GeneratedLinks_RejectOnlyTheMatchingInput()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        var links = window.Navigation.Links;
        var transition = new PageScopeNavigationPausedTransition();
        window.Section.PageTransition = transition;
        var qr = new Uri("travel://scanner/QR");
        var first = links.OpenAsync(qr);

        // Act
        Task<NavigationResult> different;
        try
        {
            await transition.Started.WaitAsync(PageScopeNavigationFixture.Timeout);
            (await links.OpenAsync(qr).WaitAsync(PageScopeNavigationFixture.Timeout))
                .Should().Be(NavigationResult.Rejected);
            different = links.OpenAsync(new Uri("travel://scanner/Aztec"));
        }
        finally
        {
            transition.Finish();
        }

        // Assert
        (await first.WaitAsync(PageScopeNavigationFixture.Timeout)).Should().Be(NavigationResult.Completed);
        (await different.WaitAsync(PageScopeNavigationFixture.Timeout)).Should().Be(NavigationResult.Completed);
        window.Section.NavigationStack.Should().HaveCount(3);
    }
}
