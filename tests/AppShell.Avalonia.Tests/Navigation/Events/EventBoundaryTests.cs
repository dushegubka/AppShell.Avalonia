namespace AppShell.Avalonia.Tests.Navigation.Events;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Registration;
using Microsoft.Extensions.DependencyInjection;

public sealed class EventBoundaryTests
{
    [AvaloniaFact]
    public async Task Selection_ObserverSeesCommittedSnapshot()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        ShellSectionId? observed = null;
        var navigation = fixture.Session.Navigation;
        using var sub =
            fixture.Session.NavigationEvents.Subscribe<SectionChanged>(_ => observed = navigation.Current.Section);

        // Act
        fixture.Shell.SelectedIndex = 1;

        // Assert
        observed.Should().Be(new ShellSectionId("other"));
    }

    [AvaloniaFact]
    public async Task SubscribeDuringGuard_ReportsPushAfterApproval()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Section.CurrentPage!.Navigating += _ => gate.Task;
        var push = fixture.Section.PushAsync(new ContentPage());
        var received = new List<PagePushed>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<PagePushed>(received.Add);

        // Act
        gate.SetResult();
        await push.WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        received.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task ReusedObject_AfterPop_DoesNotInheritAnEarlierKey()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var page = new ContentPage();
        var received = new List<PagePushed>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<PagePushed>(received.Add);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page)
        {
            Options = new ShellPageOptions { Key = new ShellPageKey(1) }
        });
        await fixture.Session.Navigation.GoBackAsync();

        // Act
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(page));

        // Assert
        received[1].Current.Key.Should().BeNull();
        received[1].Current.InstanceId.Should().Be(received[0].Current.InstanceId);
    }

    [AvaloniaFact]
    public async Task Content_UsesTheSuppliedModelOverInheritedDataContext()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        fixture.Shell.DataContext = new object();
        var received = new List<PagePushed>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<PagePushed>(received.Add);

        // Act
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(new Version(2, 0)));

        // Assert
        received.Single().Current.ViewModelType.Should().Be(typeof(Version));
    }

    [AvaloniaFact]
    public async Task ScopedGroup_SeesTheOriginalSession()
    {
        // Arrange
        var services = new ServiceCollection().AddAppShellSession()
            .AddAppShellGroupState<INavigationEvents>(static provider =>
                provider.GetRequiredService<INavigationEvents>())
            .AddScoped(static provider => new RegisteredPage(
                provider.GetRequiredService<ShellGroupState<INavigationEvents>>().Value));
        await using var container = services.BuildServiceProvider(validateScopes: true);
        await using var fixture = new PageScopeNavigationFixture(
            pageScopeFactory: container.GetRequiredService<IServiceScopeFactory>());

        // Act
        await fixture.Session.PushAsync<RegisteredPage>(new ShellPageOptions { Group = new ShellPageGroup() });

        // Assert
        fixture.Section.CurrentPage!.DataContext.Should().BeSameAs(fixture.Session.NavigationEvents);
    }

    [AvaloniaFact]
    public async Task DuplicateDuringFactory_DoesNotBypassRejection()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var events = new List<NavigationRejected>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<NavigationRejected>(events.Add);
        var options = new ShellPageOptions
        {
            Key = new ShellPageKey(7), DuplicatePolicy = ShellPageDuplicatePolicy.Reject
        };
        var gate = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = fixture.Session.Navigation.PushAsync(
            new ShellPageRequest(_ => new(gate.Task)) { Options = options });

        // Act
        var result = await fixture.Session.Navigation.PushAsync(
            new ShellPageRequest("duplicate") { Options = options });
        gate.SetResult(new ShellPageContent("original"));
        await first.WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        events.Should().ContainSingle().Which.Result.Should().Be(result);
    }
}
