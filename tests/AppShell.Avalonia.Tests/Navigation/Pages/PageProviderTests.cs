namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class PageProviderTests
{
    [AvaloniaFact]
    public async Task RegisteredPage_OpensTheExactInstanceFromTheWindowProviderOnTheUiThread()
    {
        // Arrange
        var viewModel = new object();
        var page = new RegisteredPage(viewModel);
        var services = new PageProvider(page);
        await using var fixture = new PageScopeNavigationFixture(services);

        // Act
        var result = await Task.Run(() => fixture.Session.Navigation.PushAsync<RegisteredPage>())
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage.Should().BeSameAs(page);
        page.DataContext.Should().BeSameAs(viewModel);
        services.RequestedTypes.Should().Equal(typeof(RegisteredPage));
        services.ResolvedOnUiThread.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task RegisteredPage_WithoutAnAttachedHostDoesNotResolveServices()
    {
        // Arrange
        var services = new PageProvider(new RegisteredPage(new object()));
        await using var session = new AppShellSession { PageServices = services };

        // Act
        var result = await session.Navigation.PushAsync<RegisteredPage>();

        // Assert
        result.Should().Be(NavigationResult.HostUnavailable);
        services.RequestedTypes.Should().BeEmpty();
    }

    [AvaloniaTheory]
    [InlineData(false, "*PageServices*")]
    [InlineData(true, "*RegisteredPage*")]
    public async Task RegisteredPage_MissingConfigurationFailsWithoutChangingTheStack(bool hasProvider, string message)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture(hasProvider ? new PageProvider(null) : null);

        // Act
        Func<Task> open = () => fixture.Session.Navigation.PushAsync<RegisteredPage>();

        // Assert
        await open.Should().ThrowAsync<InvalidOperationException>().WithMessage(message);
        fixture.Section.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task RegisteredPage_CachedInstanceDoesNotDuplicateAnExistingEntry()
    {
        // Arrange
        var page = new RegisteredPage(new object());
        var services = new PageProvider(page);
        await using var fixture = new PageScopeNavigationFixture(services);
        await fixture.Session.Navigation.PushAsync<RegisteredPage>();

        // Act
        var repeated = await fixture.Session.Navigation.PushAsync<RegisteredPage>();

        // Assert
        repeated.Should().Be(NavigationResult.Completed);
        fixture.Section.NavigationStack.Should().HaveCount(2);
        fixture.Section.CurrentPage.Should().BeSameAs(page);

        // Act
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest("details"));
        var buried = await fixture.Session.Navigation.PushAsync<RegisteredPage>();

        // Assert
        buried.Should().Be(NavigationResult.Rejected);
        fixture.Section.NavigationStack.Should().HaveCount(3);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("details");
    }
}
