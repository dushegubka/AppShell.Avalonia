namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Navigation.Sections;

public sealed class ReplaceStackIsolationTests
{
    [AvaloniaFact]
    public async Task ReplaceStack_DuplicateJoinDoesNotJoinARegularReplace()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gate = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var navigation = fixture.Session.StackNavigation;
        var options = new ShellPageOptions
        {
            Key = new ShellPageKey(77),
            DuplicatePolicy = ShellPageDuplicatePolicy.Join
        };
        var first = navigation.ReplaceStackAsync(new ShellPageRequest(_ =>
        {
            entered.TrySetResult();
            return new ValueTask<ShellPageContent>(gate.Task);
        }) { Options = options });
        await entered.Task.WaitAsync(PageScopeNavigationFixture.Timeout);

        // Act
        var duplicate = navigation.ReplaceStackAsync(new ShellPageRequest(_ => throw new InvalidOperationException())
            { Options = options });
        var replace = navigation.ReplaceAsync(new ShellPageRequest("last") { Options = options });
        gate.SetResult(new ShellPageContent("first"));
        var results = await Task.WhenAll(first, duplicate, replace).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        results.Should().OnlyContain(status => status == NavigationResult.Completed);
        navigation.Current.CurrentContent.Should().Be("last");
        fixture.Section.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task ReplaceStack_ScopedPageFromAnotherSection_IsRejected()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var foreign = fixture.OtherSection.CurrentPage!;
        await fixture.Section.PushAsync(new ContentPage());
        var before = fixture.Section.NavigationStack.ToArray();

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceStackAsync(new ShellPageRequest(foreign));

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Section.NavigationStack.Should().Equal(before);
        fixture.OtherSection.CurrentPage.Should().BeSameAs(foreign);
    }

    [AvaloniaFact]
    public async Task ReplaceStack_DuringNativeTransition_DoesNotStartFactory()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var transition = new PageScopeNavigationPausedTransition();
        var next = new ContentPage();
        var opening = fixture.Section.PushAsync(next, transition);
        NavigationResult result;
        try
        {
            await transition.Started.WaitAsync(PageScopeNavigationFixture.Timeout);

            // Act
            result = await fixture.Session.StackNavigation.ReplaceStackAsync(
                    new ShellPageRequest(_ => throw new InvalidOperationException()))
                .WaitAsync(PageScopeNavigationFixture.Timeout);
        }
        finally
        {
            transition.Finish();
            await opening.WaitAsync(PageScopeNavigationFixture.Timeout);
        }

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Section.CurrentPage.Should().BeSameAs(next);
        fixture.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task ReplaceStack_ExplicitSection_ReplacesOnlyThatStack()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var original = fixture.Section.CurrentPage;
        fixture.OtherSection.PageTransition = null;
        await fixture.OtherSection.PushAsync(new ContentPage());
        var target = new ContentPage();

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceStackAsync(new ShellPageRequest(target)
        {
            Options = new ShellPageOptions { Section = new ShellSectionId("other") }
        });

        // Assert
        result.Should().Be(NavigationResult.Completed);
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
        fixture.OtherSection.NavigationStack.Should().ContainSingle().Which.Should().BeSameAs(target);
        fixture.Section.CurrentPage.Should().BeSameAs(original);
    }
}
