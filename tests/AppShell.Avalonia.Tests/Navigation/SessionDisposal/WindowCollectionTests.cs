namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class WindowCollectionTests
{
    [AvaloniaFact]
    public async Task Close_RetainedSessionAndSubscriptionTokens_ReleaseWindowAndHandlers()
    {
        // Arrange
        var probe = new CollectionProbe();

        // Act
        var windows =
            new List<(AppShellSession Session, IDisposable Subscription, IAsyncEventSubscription AsyncSubscription)>();
        for (var i = 0; i < 10; i++)
        {
            windows.Add(await CloseWindowAsync(probe).WaitAsync(PageScopeNavigationFixture.Timeout));
        }

        // Assert
        await probe.VerifyReleasedAsync();
        foreach (var retained in windows)
        {
            retained.Session.Navigation.Current.CurrentContent.Should().BeNull();
            retained.Subscription.Dispose();
            await retained.AsyncSubscription.DisposeAsync().AsTask().WaitAsync(PageScopeNavigationFixture.Timeout);
        }
    }

    private static async Task<(AppShellSession Session, IDisposable Subscription, IAsyncEventSubscription
            AsyncSubscription)>
        CloseWindowAsync(CollectionProbe probe)
    {
        await using var fixture = new LifetimeWindow();
        var synchronous = new object();
        var asynchronous = new object();
        var events = fixture.Session.NavigationEvents;
        var subscription = events.Subscribe<PagePushed>(_ => GC.KeepAlive(synchronous));
        var handled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var asyncSubscription = events.Subscribe<PagePushed>((_, _) =>
        {
            GC.KeepAlive(asynchronous);
            handled.TrySetResult();
            return Task.CompletedTask;
        }, EventConcurrency.Sequential, EventExecution.Background);
        var status = await fixture.Session.Navigation.PushAsync(new ShellPageRequest("detail"));
        status.Should().Be(NavigationResult.Completed);
        await handled.Task.WaitAsync(PageScopeNavigationFixture.Timeout);

        probe.Watch(fixture.Window);
        probe.Watch(fixture.Shell);
        probe.Watch(fixture.Host);
        probe.Watch(fixture.Section.CurrentPage!);
        probe.Watch(synchronous);
        probe.Watch(asynchronous);
        return (fixture.Session, subscription, asyncSubscription);
    }
}
