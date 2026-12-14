namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class ReplaceStackTransitionTests
{
    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task ReplaceStack_NativePushFromCallback_KeepsOnlyNewHistory(bool afterTransition, bool animatePush)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var section = fixture.Section;
        await section.PushAsync(new ContentPage());
        await section.PushAsync(new ContentPage());
        var target = new ContentPage();
        var next = new ContentPage();
        var transition = animatePush ? new PageScopeNavigationPausedTransition() : null;
        Task? pushed = null;
        if (afterTransition)
        {
            section.PropertyChanged += (_, args) =>
            {
                if (args.Property == NavigationPage.IsNavigatingProperty && !section.IsNavigating &&
                    ReferenceEquals(section.CurrentPage, target))
                {
                    pushed = section.PushAsync(next, transition);
                }
            };
        }
        else
        {
            section.PageRemoved += (_, _) => pushed ??= section.PushAsync(next, transition);
        }

        // Act
        var replacing = fixture.Session.StackNavigation.ReplaceStackAsync(new ShellPageRequest(target));
        if (transition is not null)
        {
            try
            {
                await transition.Started.WaitAsync(PageScopeNavigationFixture.Timeout);
                replacing.IsCompleted.Should().BeFalse();
            }
            finally
            {
                transition.Finish();
            }
        }

        var result = await replacing.WaitAsync(PageScopeNavigationFixture.Timeout);
        if (pushed is not null)
        {
            await pushed.WaitAsync(PageScopeNavigationFixture.Timeout);
        }

        // Assert
        result.Should().Be(NavigationResult.Completed);
        section.NavigationStack.Should().Equal(target, next);
    }

    [AvaloniaFact]
    public async Task ReplaceStack_ShellDetachedDuringTransition_DoesNotLeaveOldHistory()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var section = fixture.Section;
        await section.PushAsync(new ContentPage());
        var target = new ContentPage();
        var transition = new PageScopeNavigationPausedTransition();
        var request = new ShellPageRequest(target)
        {
            Options = new ShellPageOptions { Transitions = new ShellPageTransitions(transition, null) }
        };

        // Act
        var opening = fixture.Session.StackNavigation.ReplaceStackAsync(request);
        try
        {
            await transition.Started.WaitAsync(PageScopeNavigationFixture.Timeout);
            fixture.Shell.Session = null;
        }
        finally
        {
            transition.Finish();
        }

        var result = await opening.WaitAsync(PageScopeNavigationFixture.Timeout);
        fixture.Shell.Session = fixture.Session;

        // Assert
        result.Should().Be(NavigationResult.HostUnavailable);
        section.NavigationStack.Should().ContainSingle().Which.Should().BeSameAs(target);
        fixture.Session.Navigation.CanGoBack.Should().BeFalse();
    }
}
