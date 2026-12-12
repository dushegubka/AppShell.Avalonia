namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class ReplacePageTests
{
    [AvaloniaFact]
    public async Task Replace_UsesFactoryAndReleasesOldPageWithoutAddingHistory()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var oldLifetime = new PageScopeNavigationTrackingLifetime();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("payment", Lifetime: oldLifetime))));

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceAsync(new ShellPageRequest("receipt"));
        await fixture.Session.WhenPagesReleasedAsync();

        // Assert
        result.Should().Be(NavigationResult.Completed);
        oldLifetime.Released.Should().BeTrue();
        fixture.Section.NavigationStack.Cast<ContentPage>().Select(page => page.Content)
            .Should().Equal("root", "receipt");
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("root");
    }

    [AvaloniaFact]
    public async Task Replace_RejectsPageThatBelongsToAnotherSectionWithoutChangingEitherStack()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var active = fixture.Section.CurrentPage;
        var foreign = fixture.OtherSection.CurrentPage!;

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceAsync(new ShellPageRequest(foreign));

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Section.CurrentPage.Should().BeSameAs(active);
        fixture.OtherSection.CurrentPage.Should().BeSameAs(foreign);
    }

    [AvaloniaFact]
    public async Task Replace_RejectsPageClaimedByAnotherSectionWhileGuardWaits()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var permit = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded editor", CanLeaveAsync: _ =>
            {
                entered.TrySetResult();
                return new ValueTask<bool>(permit.Task);
            }))));
        var active = fixture.Section.CurrentPage;
        var replacement = new ContentPage { Content = "replacement" };

        // Act
        var replacing = fixture.Session.StackNavigation.ReplaceAsync(new ShellPageRequest(replacement));
        try
        {
            await entered.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
            await fixture.OtherSection.PushAsync(replacement, null);
        }
        finally
        {
            permit.TrySetResult(true);
        }

        // Assert
        (await replacing.WaitAsync(PageScopeNavigationFixture.Timeout)).Should().Be(NavigationResult.Rejected);
        fixture.Section.CurrentPage.Should().BeSameAs(active);
        fixture.OtherSection.CurrentPage.Should().BeSameAs(replacement);
    }

    [AvaloniaFact]
    public async Task Replace_WhenVetoedReleasesUnusedFactoryResources()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("guarded page", CanLeaveAsync: static _ => ValueTask.FromResult(false)))));
        var newLifetime = new PageScopeNavigationTrackingLifetime();
        var request = new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("replacement", Lifetime: newLifetime)));

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceAsync(request);
        await fixture.Session.WhenPagesReleasedAsync();

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Session.Navigation.Current.CurrentContent.Should().Be("guarded page");
        newLifetime.Released.Should().BeTrue();
    }
}
