namespace AppShell.Avalonia.Tests.Navigation.Lifetimes;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.SessionDisposal.Support;
using global::AppShell.Avalonia.Tests.Navigation.Windows.Support;

public sealed class ReleaseOrderingTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task CleanupSubscriberThrows_FollowingObserverReceivesOriginalError()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var pending = new PendingRelease();
        var error = new FormatException();
        Exception? observed = null;
        f.Session.PageCleanupFailed += (_, _) => throw new InvalidOperationException();
        f.Session.PageCleanupFailed += (_, e) => observed = e;
        await f.Session.Navigation.PushAsync(new ShellPageContent("main", Lifetime: pending)).WaitAsync(_timeout);

        // Act
        await f.Session.Navigation.GoBackAsync().WaitAsync(_timeout);
        pending.Finish.TrySetException(error);
        await f.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);

        // Assert
        observed.Should().BeSameAs(error);
    }

    [AvaloniaFact]
    public async Task SlowDisposal_IndependentSectionCanReleaseButShutdownWaits()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var slow = new PendingRelease();
        var other = new WindowResource();
        await nav.PushAsync(new ShellPageContent("main", Lifetime: slow)).WaitAsync(_timeout);
        await nav.GoBackAsync().WaitAsync(_timeout);
        await slow.Started.Task.WaitAsync(_timeout);

        // Act
        try
        {
            await nav.SelectSectionAsync(new ShellSectionId("other")).WaitAsync(_timeout);
            await nav.PushAsync(new ShellPageContent("other", Lifetime: other)).WaitAsync(_timeout);
            await nav.GoBackAsync().WaitAsync(_timeout);

            // Assert
            other.Disposals.Should().Be(1);
            f.Session.WhenPagesReleasedAsync().IsCompleted.Should().BeFalse();
        }
        finally
        {
            slow.Finish.TrySetResult();
        }

        await f.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        slow.Calls.Should().Be(1);
    }
}
