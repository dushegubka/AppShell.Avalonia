namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class PageScopeLifetimeTests
{
    [AvaloniaFact]
    public async Task RegisteredPageScope_IsReleasedOnlyAfterBackClosesItsPage()
    {
        // Arrange
        var firstPage = new RegisteredPage(new object());
        var secondPage = new RegisteredPage(new object());
        var firstScope = new TrackingServiceScope(new PageProvider(firstPage));
        var secondScope = new TrackingServiceScope(new PageProvider(secondPage));
        await using var fixture =
            new PageScopeNavigationFixture(pageScopeFactory: new ScopeFactory(firstScope, secondScope));

        // Act
        (await fixture.Session.Navigation.PushAsync<RegisteredPage>()).Should().Be(NavigationResult.Completed);
        (await fixture.Session.Navigation.PushAsync<RegisteredPage>()).Should().Be(NavigationResult.Completed);

        // Assert
        fixture.Section.CurrentPage.Should().BeSameAs(secondPage);
        firstScope.DisposeCount.Should().Be(0);
        secondScope.DisposeCount.Should().Be(0);

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.Session.WhenPagesReleasedAsync();

        fixture.Section.CurrentPage.Should().BeSameAs(firstPage);
        firstScope.DisposeCount.Should().Be(0);
        secondScope.DisposeCount.Should().Be(1);

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.Session.WhenPagesReleasedAsync();

        firstScope.DisposeCount.Should().Be(1);
        secondScope.DisposeCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task RegisteredPageScope_IsReleasedWhenTheCurrentPageRejectsPush()
    {
        // Arrange
        var scope = new TrackingServiceScope(new PageProvider(new RegisteredPage(new object())));
        await using var fixture = new PageScopeNavigationFixture(pageScopeFactory: new ScopeFactory(scope));
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded page", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));
        var current = fixture.Section.CurrentPage;

        // Act
        var result = await fixture.Session.Navigation.PushAsync<RegisteredPage>();
        await fixture.Session.WhenPagesReleasedAsync();

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Section.CurrentPage.Should().BeSameAs(current);
        fixture.Section.NavigationStack.Should().HaveCount(2);
        scope.DisposeCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task RegisteredPageScope_IsReleasedWhenResolutionFails()
    {
        // Arrange
        var scope = new TrackingServiceScope(new PageProvider(null));
        await using var fixture = new PageScopeNavigationFixture(pageScopeFactory: new ScopeFactory(scope));

        // Act
        Func<Task> open = () => fixture.Session.Navigation.PushAsync<RegisteredPage>();

        // Assert
        await open.Should().ThrowAsync<InvalidOperationException>().WithMessage("*RegisteredPage*");
        await fixture.Session.WhenPagesReleasedAsync();

        fixture.Section.NavigationStack.Should().ContainSingle();
        scope.DisposeCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task RegisteredPageScope_DoesNotLeaveADisposedPageInAReaddedSection()
    {
        // Arrange
        var page = new RegisteredPage(new object());
        var scope = new TrackingServiceScope(new PageProvider(page));
        await using var fixture = new PageScopeNavigationFixture(pageScopeFactory: new ScopeFactory(scope));
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("unscoped page"));
        await fixture.Session.Navigation.PushAsync<RegisteredPage>();
        var disposeCountDuringNavigation = -1;
        page.NavigatedFrom += (_, _) => disposeCountDuringNavigation = scope.DisposeCount;

        // Act
        fixture.Shell.Items.Remove(fixture.Section);
        await fixture.Session.WhenPagesReleasedAsync();
        fixture.Shell.Items.Add(fixture.Section);
        var selected = await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("main"));

        // Assert
        selected.Should().Be(NavigationResult.Completed);
        disposeCountDuringNavigation.Should().Be(0);
        scope.DisposeCount.Should().Be(1);
        fixture.Section.NavigationStack.Should().HaveCount(2).And.NotContain(page);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("unscoped page");
    }

    [AvaloniaFact]
    public async Task RegisteredPageScope_WaitsForTheNativeTransitionBeforeRemovingItsPage()
    {
        // Arrange
        var page = new RegisteredPage(new object());
        var scope = new TrackingServiceScope(new PageProvider(page));
        await using var fixture = new PageScopeNavigationFixture(pageScopeFactory: new ScopeFactory(scope));
        var transition = new PageScopeNavigationPausedTransition();
        fixture.Section.PageTransition = transition;
        var opening = fixture.Session.Navigation.PushAsync<RegisteredPage>();

        // Act
        try
        {
            await transition.Started.WaitAsync(PageScopeNavigationFixture.Timeout);
            fixture.Shell.Items.Remove(fixture.Section);
            scope.DisposeCount.Should().Be(0);
        }
        finally
        {
            transition.Finish();
        }

        // Assert
        (await opening.WaitAsync(PageScopeNavigationFixture.Timeout)).Should().Be(NavigationResult.Rejected);
        await fixture.Session.WhenPagesReleasedAsync();

        fixture.Section.NavigationStack.Should().ContainSingle();
        scope.DisposeCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task RegisteredPageScope_IsNotCreatedWhenNoHostIsAttached()
    {
        // Arrange
        var factory = new ScopeFactory();
        await using var session = new AppShellSession { PageScopeFactory = factory };

        // Act
        var result = await session.Navigation.PushAsync<RegisteredPage>();

        // Assert
        result.Should().Be(NavigationResult.HostUnavailable);
        factory.CreatedCount.Should().Be(0);
    }
}
