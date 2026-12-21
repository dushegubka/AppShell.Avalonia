namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Regions;
using Support;

public sealed class PageReleaseTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DisposePage_AwaitingItsOwnReleaseOrShutdown_RejectsAndLeavesSessionUsable(bool closeOwner)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var session = fixture.Session;
        Exception? failure = null;
        var resource = new PageLifetime
        {
            OnRelease = async () =>
            {
                await Task.Yield();
                try
                {
                    var wait = closeOwner ? session.DisposeAsync().AsTask() : session.WhenPagesReleasedAsync();
                    await wait.WaitAsync(_timeout);
                }
                catch (Exception error)
                {
                    failure = error;
                }
            }
        };
        var nav = session.Navigation;
        await nav.PushAsync(new ShellPageContent("detail", Lifetime: resource)).WaitAsync(_timeout);

        // Act
        var back = await nav.GoBackAsync().WaitAsync(_timeout);
        await session.WhenPagesReleasedAsync().WaitAsync(_timeout + _timeout);

        // Assert
        back.Should().Be(NavigationResult.Completed);
        failure.Should().BeOfType<InvalidOperationException>();
        (await nav.PushAsync(new ShellPageRequest("next")).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DisposePage_RegionWasDetachedWhileDisposing_CannotWaitOnParentQueue(bool close)
    {
        // Arrange
        await using var f = new RegionFixture();
        var window = f.Window.Session;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var observed = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var lifetime = new PageLifetime
        {
            OnRelease = async () =>
            {
                started.SetResult();
                await resume.Task.WaitAsync(_timeout);
                try
                {
                    var wait = close ? window.DisposeAsync().AsTask() : window.WhenPagesReleasedAsync();
                    await wait.WaitAsync(_timeout);
                    observed.TrySetResult(null);
                }
                catch (Exception error)
                {
                    observed.TrySetResult(error);
                }
            }
        };
        await f.Reader.PushAsync(new ShellPageRequest("reader")).WaitAsync(_timeout);
        await f.Reader.PushAsync(new ShellPageContent("file", Lifetime: lifetime)).WaitAsync(_timeout);
        await f.Reader.GoBackAsync().WaitAsync(_timeout);
        await started.Task.WaitAsync(_timeout);

        // Act
        var result = await f.Root.ReplaceStackAsync(new ShellPageRequest("next")).WaitAsync(_timeout);
        resume.SetResult();

        // Assert
        result.Should().Be(NavigationResult.Completed);
        (await observed.Task.WaitAsync(_timeout + _timeout)).Should().BeOfType<InvalidOperationException>();
        await window.WhenPagesReleasedAsync().WaitAsync(_timeout);
        window.Navigation.Current.CurrentContent.Should().Be("next");
    }

    [AvaloniaFact]
    public async Task DisposePage_OtherStackStillDraining_WaitsOnlyForThatStack()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        await using var other = new PageScopeNavigationFixture();
        var second = other.Session;
        var blocker = new PendingRelease();
        await second.Navigation.PushAsync(new ShellPageContent("B", Lifetime: blocker)).WaitAsync(_timeout);
        await second.Navigation.GoBackAsync().WaitAsync(_timeout);
        await blocker.Started.Task.WaitAsync(_timeout);
        var finished = false;
        var resource = new PageLifetime
        {
            OnRelease = async () =>
            {
                await second.WhenPagesReleasedAsync().WaitAsync(_timeout);
                finished = true;
            }
        };
        var first = fixture.Session;
        try
        {
            await first.Navigation.PushAsync(new ShellPageContent("A", Lifetime: resource)).WaitAsync(_timeout);

            // Act
            await first.Navigation.GoBackAsync().WaitAsync(_timeout);

            // Assert
            first.WhenPagesReleasedAsync().IsCompleted.Should().BeFalse();
        }
        finally
        {
            blocker.Finish.TrySetResult();
        }

        await first.WhenPagesReleasedAsync().WaitAsync(_timeout);
        finished.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task SlowDisposal_AtCapacity_RejectsOpeningsUntilCleanupCatchesUp()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture(maxPending: 0);
        await using var other = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var blocker = new PendingRelease();
        var releases = new List<PageLifetime>();
        var resource = new PageLifetime();
        var ready = new ShellPageContent("owned", Lifetime: resource);
        var created = 0;
        var request = new ShellPageRequest(_ =>
        {
            created++;
            return ValueTask.FromResult(new ShellPageContent("deferred"));
        });
        var lazy = new ShellSection { Id = "lazy", RootPageRequest = request };
        f.Shell.Items.Add(lazy);
        try
        {
            var detail = new ShellPageRequest("detail") { Options = PageOptions.ReuseExisting(27) };
            await nav.PushAsync(detail).WaitAsync(_timeout);
            var original = f.Section.CurrentPage;
            await nav.PushAsync(new ShellPageRequest("attachment")).WaitAsync(_timeout);
            await FillReleaseQueueAsync(nav, blocker, releases);

            // Act
            var open = await nav.PushAsync(request).WaitAsync(_timeout);
            var replace = await nav.ReplaceStackAsync(request).WaitAsync(_timeout);
            var supplied = await nav.PushAsync(ready).WaitAsync(_timeout);
            var root = await nav.SelectSectionAsync(new ShellSectionId("lazy")).WaitAsync(_timeout);

            // Assert
            new[] { open, replace, supplied, root }.Should().OnlyContain(r => r == NavigationResult.QueueFull);
            created.Should().Be(0);
            resource.Released.Should().BeFalse();
            f.Shell.SelectedSection.Should().BeSameAs(f.Section);
            f.Section.StackDepth.Should().Be(3);
            var returnToDetail = new ShellPageRequest("unused")
            {
                Options = PageOptions.ReuseExisting(27) with { Section = new ShellSectionId("main") }
            };
            (await nav.PushAsync(returnToDetail).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
            f.Section.CurrentPage.Should().BeSameAs(original);
            f.Section.StackDepth.Should().Be(2);
            (await nav.PushAsync(detail).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
            (await nav.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
            f.Section.BackTarget = lazy;
            (await nav.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
            f.Shell.SelectedSection.Should().BeSameAs(lazy);
            (await other.Session.Navigation.PushAsync(request).WaitAsync(_timeout)).Should()
                .Be(NavigationResult.Completed);
        }
        finally
        {
            blocker.Finish.TrySetResult();
            await f.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        }

        releases.Should().OnlyContain(lifetime => lifetime.Released);
        (await nav.PushAsync(ready).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        (await nav.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        await f.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        resource.Released.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SlowDisposal_SelectingLazyRootInView_KeepsCommittedPageUntilRetry(bool direct)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var blocker = new PendingRelease();
        var lazy = new ShellSection { Id = "lazy", RootPageRequest = new ShellPageRequest("root") };
        f.Shell.Items.Add(lazy);
        try
        {
            await FillReleaseQueueAsync(nav, blocker, []);

            // Act
            if (direct)
            {
                f.Shell.SelectedItem = lazy;
            }
            else
            {
                f.Shell.ActiveItem = lazy;
            }

            Dispatcher.UIThread.RunJobs();

            // Assert
            f.Shell.SelectedItem.Should().BeSameAs(f.Section);
            f.Shell.ActiveItem.Should().BeSameAs(f.Section);
            lazy.CurrentPage.Should().BeNull();
        }
        finally
        {
            blocker.Finish.TrySetResult();
            await f.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        }

        (await nav.SelectSectionAsync(new ShellSectionId("lazy")).WaitAsync(_timeout))
            .Should().Be(NavigationResult.Completed);
        lazy.CurrentPage.Should().NotBeNull();
    }

    private static async Task FillReleaseQueueAsync(INavigator nav, PendingRelease blocker, List<PageLifetime> releases)
    {
        const int Capacity = 64;
        await nav.PushAsync(new ShellPageContent("blocking", Lifetime: blocker)).WaitAsync(_timeout);
        await nav.GoBackAsync().WaitAsync(_timeout);
        await blocker.Started.Task.WaitAsync(_timeout);
        for (var index = 1; index < Capacity; index++)
        {
            var lifetime = new PageLifetime();
            releases.Add(lifetime);
            var push = await nav.PushAsync(new ShellPageContent(index, Lifetime: lifetime)).WaitAsync(_timeout);
            push.Should().Be(NavigationResult.Completed);
            (await nav.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        }
    }
}
