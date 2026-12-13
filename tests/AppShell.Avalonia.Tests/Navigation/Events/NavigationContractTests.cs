namespace AppShell.Avalonia.Tests.Navigation.Events;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Navigation.Registration;
using Microsoft.Extensions.DependencyInjection;

public sealed class NavigationContractTests
{
    [AvaloniaFact]
    public async Task UnknownViewModel_ReportsTheSameOutcomeAsTheCaller()
    {
        // Arrange
        await using var container = new ServiceCollection().AddAppShellSession().BuildServiceProvider();
        await using var window = container.CreateAsyncScope();
        var events = window.ServiceProvider.GetRequiredService<INavigationEvents>();
        var requests = window.ServiceProvider.GetRequiredService<IAppShellViewModelNavigation>();
        var rejected = new List<NavigationRejected>();
        using var sub = events.Subscribe<NavigationRejected>(rejected.Add);

        // Act
        var result = await requests.PushViewModelAsync<Version>();

        // Assert
        result.Should().Be(NavigationResult.UnknownPage);
        rejected.Should().ContainSingle().Which.Result.Should().Be(result);
    }

    [AvaloniaFact]
    public async Task Reselect_NoAction_PreservesThePendingDuplicateReservation()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var events = new List<ShellNavigationEvent>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);
        var options = new ShellPageOptions
        {
            Key = new ShellPageKey(77), DuplicatePolicy = ShellPageDuplicatePolicy.Reject
        };
        var gate = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = fixture.Session.Navigation.PushAsync(
            new ShellPageRequest(_ => new(gate.Task)) { Options = options });

        // Act
        fixture.Shell.SelectItemCommand.Execute(fixture.Section);
        var second = fixture.Session.Navigation.PushAsync(new ShellPageRequest("duplicate") { Options = options });
        gate.SetResult(new ShellPageContent("first"));
        await first.WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        (await second.WaitAsync(PageScopeNavigationFixture.Timeout)).Should().Be(NavigationResult.Rejected);
        events.OfType<SectionReselected>().Should().ContainSingle();
        events.OfType<PagePushed>().Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task ThrowingNavigatedTo_ReportsBothCommitAndFailure()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var page = new ContentPage();
        page.NavigatedTo += (_, _) => throw new FormatException();
        var changes = new List<ShellNavigationEvent>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(changes.Add);

        // Act
        var navigation = fixture.Session.Navigation;
        Func<Task> push = () => navigation.PushAsync(new ShellPageRequest(page));

        // Assert
        await push.Should().ThrowAsync<FormatException>();
        fixture.Section.CurrentPage.Should().BeSameAs(page);
        changes.Select(change => change.GetType()).Should().Equal(typeof(PagePushed), typeof(NavigationFailed));
    }

    [AvaloniaFact]
    public async Task CanceledRequest_AndOverlayBack_DoNotPublishNavigation()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var events = new List<ShellNavigationEvent>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);

        // Act
        var navigation = fixture.Session.Navigation;
        Func<Task> canceled = () => navigation.PushAsync(new ShellPageRequest("canceled"),
            new CancellationToken(true));
        var dialog = fixture.Session.Dialogs.ConfirmAsync("Close?");
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        await fixture.Session.Navigation.GoBackAsync();
        await dialog.WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await canceled.Should().ThrowAsync<OperationCanceledException>();
        events.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task UnselectedSection_StillReportsNativeStackChangesUntilRemoved()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var events = new List<PagePushed>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<PagePushed>(events.Add);
        fixture.OtherSection.PageTransition = null;

        // Act
        await fixture.OtherSection.PushAsync(new ContentPage());
        fixture.Shell.Items.Remove(fixture.OtherSection);
        await fixture.OtherSection.PushAsync(new ContentPage());

        // Assert
        events.Should().ContainSingle().Which.Current.Section.Should().Be(new ShellSectionId("other"));
    }
}
