namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class IgnoredNavigationTests
{
    [AvaloniaFact]
    public async Task Ignore_PendingFactoryFails_DuplicateDoesNotClaimSuccessOrPublishAnEvent()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var events = new List<ShellNavigationEvent>();
        using var sub = nav.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);
        var gate = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var request = new ShellPageRequest(token => new ValueTask<ShellPageContent>(gate.Task.WaitAsync(token)))
        {
            Options = new PageOptions { Key = new ShellPageKey(42), DuplicatePolicy = ShellPageDuplicatePolicy.Ignore }
        };
        var first = nav.PushAsync(request);

        // Act
        NavigationResult status;
        try
        {
            status = await nav.PushAsync(request).WaitAsync(PageScopeNavigationFixture.Timeout);
            first.IsCompleted.Should().BeFalse();
            events.Should().BeEmpty();
        }
        finally
        {
            gate.TrySetException(new FormatException());
        }

        // Assert
        Func<Task> wait = () => first.WaitAsync(PageScopeNavigationFixture.Timeout);
        await wait.Should().ThrowAsync<FormatException>();
        events.Should().ContainSingle().Which.Should().BeOfType<NavigationFailed>();
        status.Should().Be(NavigationResult.Ignored);
        f.Section.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Ignore_DeepLinkRepeat_PreservesTheOutcomeAndOpensOnce()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var pause = new PageScopeNavigationPausedTransition();
        var options = new PageOptions
        {
            Key = new ShellPageKey(42),
            DuplicatePolicy = ShellPageDuplicatePolicy.Ignore,
            Transitions = new ShellPageTransitions(pause, null)
        };
        var uri = new Uri("mail://inbox/42");
        var links = new ShellDeepLinks(nav).MapPage("mail://inbox/{id}", AppShellPages.RegionMessage, options);
        var first = links.OpenAsync(uri);
        DeepLinkResult second;

        // Act
        try
        {
            await pause.Started.WaitAsync(PageScopeNavigationFixture.Timeout);
            second = await links.OpenDetailedAsync(uri).WaitAsync(PageScopeNavigationFixture.Timeout);
        }
        finally
        {
            pause.Finish();
        }

        // Assert
        (await first.WaitAsync(PageScopeNavigationFixture.Timeout)).Should().Be(NavigationResult.Completed);
        second.Status.Should().Be(DeepLinkStatus.Ignored);
        second.Navigation.Should().Be(NavigationResult.Ignored);
        f.Section.StackDepth.Should().Be(2);
    }
}
