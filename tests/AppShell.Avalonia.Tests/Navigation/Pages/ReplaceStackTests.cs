namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Events;

public sealed class ReplaceStackTests
{
    [AvaloniaFact]
    public async Task ReplaceStack_LeavesOnlyNewRootWithoutShowingPreviousPages()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var section = fixture.Section;
        var old = section.CurrentPage!;
        var message = new ContentPage();
        var attachment = new ContentPage();
        var destination = new ContentPage();
        await section.PushAsync(message);
        await section.PushAsync(attachment);
        var visits = new List<object?>();
        old.NavigatedTo += (sender, _) => visits.Add(sender);
        message.NavigatedTo += (sender, _) => visits.Add(sender);
        destination.NavigatedTo += (sender, _) => visits.Add(sender);
        var other = fixture.OtherSection.CurrentPage;

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceStackAsync(new ShellPageRequest(destination));

        // Assert
        result.Should().Be(NavigationResult.Completed);
        visits.Should().ContainSingle().Which.Should().BeSameAs(destination);
        section.NavigationStack.Should().ContainSingle().Which.Should().BeSameAs(destination);
        fixture.OtherSection.CurrentPage.Should().BeSameAs(other);
        fixture.Session.Navigation.CanGoBack.Should().BeFalse();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.NoHistory);
    }

    [AvaloniaFact]
    public async Task ReplaceStack_TopDenies_LeavesStackIntactAndReleasesUnusedTarget()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var top = new ContentPage();
        var calls = 0;
        AppShell.SetCanLeaveCommand(top, new SectionLeaveCommand(request =>
        {
            calls++;
            request.Deny();
        }));
        await fixture.Section.PushAsync(top);
        var original = fixture.Section.NavigationStack.ToArray();
        var unused = new PageScopeNavigationTrackingLifetime();
        var target = new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent("other", Lifetime: unused)));
        var events = new List<ShellNavigationEvent>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceStackAsync(target);
        await fixture.Session.WhenPagesReleasedAsync().WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        calls.Should().Be(1);
        result.Should().Be(NavigationResult.Rejected);
        unused.Released.Should().BeTrue();
        fixture.Section.NavigationStack.Should().Equal(original);
        events.Should().ContainSingle().Which.Should().BeOfType<NavigationRejected>();
    }

    [AvaloniaFact]
    public async Task ReplaceStack_FactoryFails_PreservesStackAndException()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        await fixture.Section.PushAsync(new ContentPage());
        var original = fixture.Section.NavigationStack.ToArray();
        var error = new FormatException();
        var navigation = fixture.Session.StackNavigation;

        // Act
        Func<Task> replace = () => navigation.ReplaceStackAsync(new ShellPageRequest(_ => throw error));

        // Assert
        (await replace.Should().ThrowAsync<FormatException>()).Which.Should().BeSameAs(error);
        fixture.Section.NavigationStack.Should().Equal(original);
    }

    [AvaloniaFact]
    public async Task ReplaceStack_NativeModalBlocksReplacementBeforeFactoryRuns()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var modal = new ContentPage();
        await fixture.Section.PushModalAsync(modal);
        var original = fixture.Section.CurrentPage;

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceStackAsync(
            new ShellPageRequest(_ => throw new InvalidOperationException()));

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Section.CurrentPage.Should().BeSameAs(original);
        fixture.Section.ModalStack.Should().ContainSingle().Which.Should().BeSameAs(modal);
    }

    [AvaloniaFact]
    public async Task ReplaceStack_EmptySection_OpensFirstPage()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        fixture.Section.RemovePage(fixture.Section.CurrentPage!);
        fixture.Section.StackDepth.Should().Be(0);
        var target = new ContentPage();

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceStackAsync(new ShellPageRequest(target));

        // Assert
        result.Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage.Should().BeSameAs(target);
        fixture.Section.StackDepth.Should().Be(1);
    }
}
