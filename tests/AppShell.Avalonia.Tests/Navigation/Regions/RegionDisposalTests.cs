namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Tests.Navigation.SessionDisposal.Support;

public sealed class RegionDisposalTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChildOperation_ClosingAncestor_RejectsSelfWaitButAllowsOwnerCleanup(bool explicitDisposal)
    {
        // Arrange
        await using var f = new RegionFixture();
        await using var child = new NavigationRegion();
        var inner = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(inner, child);
        var parent = f.Reader;
        var errors = new List<Exception>();
        parent.PageCleanupFailed += (_, exception) => errors.Add(exception);
        var outer = new ContentPage { Content = new Grid { Children = { inner } } };
        await parent.PushAsync(new ShellPageRequest(outer)).WaitAsync(RegionFixture.Timeout);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var outcome = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var life = new ShellLifecycle();
        var page = new ContentPage();
        var resource = new PageLifetime();
        life.Once(async _ =>
        {
            await start.Task.WaitAsync(RegionFixture.Timeout);
            try
            {
                if (explicitDisposal)
                {
                    await parent.DisposeAsync().AsTask().WaitAsync(RegionFixture.Timeout);
                }
                else
                {
                    var replaced = await parent.ReplaceStackAsync(new ShellPageRequest("next"))
                        .WaitAsync(RegionFixture.Timeout);
                    replaced.Should().Be(NavigationResult.Completed);
                }

                outcome.TrySetResult(null);
            }
            catch (Exception error)
            {
                outcome.TrySetResult(error);
            }
        });
        AppShell.SetLifecycle(page, life);
        await child.PushAsync(new ShellPageContent(page, Lifetime: resource)).WaitAsync(RegionFixture.Timeout);

        // Act
        start.SetResult();
        var error = await outcome.Task.WaitAsync(RegionFixture.Timeout);

        // Assert
        if (explicitDisposal)
        {
            error.Should().BeOfType<InvalidOperationException>();
            child.Parent.Should().BeSameAs(parent);
            parent.Root.Should().BeSameAs(f.Root);
            resource.Released.Should().BeFalse();
            life.IsRemoved.Should().BeFalse();
            await parent.DisposeAsync().AsTask().WaitAsync(RegionFixture.Timeout);
        }
        else
        {
            error.Should().BeNull();
            await parent.WhenPagesReleasedAsync().WaitAsync(RegionFixture.Timeout);
        }

        errors.Should().BeEmpty();
        life.IsRemoved.Should().BeTrue();
        resource.Released.Should().BeTrue();
        child.Parent.Should().BeNull();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RemovedChild_RefusesToWaitForParentStillDrainingIt(bool closeParent)
    {
        // Arrange
        await using var f = new RegionFixture();
        await using var child = new NavigationRegion();
        var inner = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(inner, child);
        var parent = f.Reader;
        var outer = new ContentPage { Content = new Grid { Children = { inner } } };
        await parent.PushAsync(new ShellPageRequest(outer)).WaitAsync(RegionFixture.Timeout);
        var removed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var outcome = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var life = new ShellLifecycle();
        var page = new ContentPage();
        life.Once(async token =>
        {
            using var registration = token.Register(() => removed.TrySetResult());
            await removed.Task.WaitAsync(RegionFixture.Timeout);
            try
            {
                var wait = closeParent ? parent.DisposeAsync().AsTask() : parent.WhenPagesReleasedAsync();
                if (wait.IsCompleted)
                {
                    await wait;
                }

                outcome.TrySetResult(null);
            }
            catch (Exception error)
            {
                outcome.TrySetResult(error);
            }
        });
        AppShell.SetLifecycle(page, life);
        await child.PushAsync(new ShellPageRequest(page)).WaitAsync(RegionFixture.Timeout);

        // Act
        await parent.ReplaceStackAsync(new ShellPageRequest("next")).WaitAsync(RegionFixture.Timeout);
        var error = await outcome.Task.WaitAsync(RegionFixture.Timeout);

        // Assert
        error.Should().BeOfType<InvalidOperationException>();
        await parent.WhenPagesReleasedAsync().WaitAsync(RegionFixture.Timeout);
        parent.Root.Should().BeSameAs(f.Root);
        life.IsRemoved.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RemovedRegion_PendingFactoryCannotCloseAncestor(bool window)
    {
        // Arrange
        await using var f = new RegionFixture();
        await using var child = new NavigationRegion();
        var inner = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(inner, child);
        var parent = f.Reader;
        var owner = f.Window.Session;
        var outer = new ContentPage { Content = new Grid { Children = { inner } } };
        await parent.PushAsync(new ShellPageRequest(outer)).WaitAsync(RegionFixture.Timeout);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Exception? failure = null;
        var open = child.PushAsync(new ShellPageRequest(async _ =>
        {
            started.SetResult();
            await resume.Task.WaitAsync(RegionFixture.Timeout);
            try
            {
                var closing = window ? owner.DisposeAsync() : parent.DisposeAsync();
                if (closing.IsCompleted)
                {
                    await closing;
                }
            }
            catch (Exception error)
            {
                failure = error;
            }

            return new ShellPageContent("detached");
        }));
        await started.Task.WaitAsync(RegionFixture.Timeout);

        // Act
        await parent.ReplaceStackAsync(new ShellPageRequest("next")).WaitAsync(RegionFixture.Timeout);
        resume.SetResult();
        await open.WaitAsync(RegionFixture.Timeout);

        // Assert
        failure.Should().BeOfType<InvalidOperationException>();
        await parent.WhenPagesReleasedAsync().WaitAsync(RegionFixture.Timeout);
        parent.Root.Should().BeSameAs(f.Root);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ChildEvent_CannotCloseItsAncestor(bool window)
    {
        // Arrange
        await using var f = new RegionFixture();
        await using var child = new NavigationRegion();
        var inner = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(inner, child);
        var parent = f.Reader;
        var owner = f.Window.Session;
        var outer = new ContentPage { Content = new Grid { Children = { inner } } };
        await parent.PushAsync(new ShellPageRequest(outer)).WaitAsync(RegionFixture.Timeout);
        var outcome = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var subscription = child.NavigationEvents.Subscribe<PagePushed>(async (_, _) =>
        {
            try
            {
                var closing = window ? owner.DisposeAsync() : parent.DisposeAsync();
                if (closing.IsCompleted)
                {
                    await closing;
                }

                outcome.TrySetResult(null);
            }
            catch (Exception error)
            {
                outcome.TrySetResult(error);
            }
        }, EventConcurrency.Sequential, EventExecution.UI);

        // Act
        await child.PushAsync(new ShellPageRequest("message")).WaitAsync(RegionFixture.Timeout);

        // Assert
        (await outcome.Task.WaitAsync(RegionFixture.Timeout)).Should().BeOfType<InvalidOperationException>();
        child.Parent.Should().BeSameAs(parent);
        parent.Root.Should().BeSameAs(f.Root);
    }

    [AvaloniaFact]
    public async Task Grandchild_WhileParentIsQueuedForRelease_CannotWaitForWindowDrain()
    {
        // Arrange
        await using var f = new RegionFixture();
        await using var child = new NavigationRegion();
        var inner = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(inner, child);
        var outer = new ContentPage { Content = new Grid { Children = { inner } } };
        await f.Reader.PushAsync(new ShellPageRequest(outer)).WaitAsync(RegionFixture.Timeout);
        var window = f.Window.Session;
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var outcome = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var life = new ShellLifecycle();
        var page = new ContentPage();
        life.Once(async _ =>
        {
            await resume.Task.WaitAsync(RegionFixture.Timeout);
            try
            {
                var drain = window.WhenPagesReleasedAsync();
                if (drain.IsCompleted)
                {
                    await drain;
                }

                outcome.TrySetResult(null);
            }
            catch (Exception error)
            {
                outcome.TrySetResult(error);
            }
        });
        AppShell.SetLifecycle(page, life);
        await child.PushAsync(new ShellPageRequest(page)).WaitAsync(RegionFixture.Timeout);
        var blocker = new PendingRelease();
        try
        {
            await f.Root.PushAsync(new ShellPageContent("held", Lifetime: blocker)).WaitAsync(RegionFixture.Timeout);
            await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);
            await blocker.Started.Task.WaitAsync(RegionFixture.Timeout);

            // Act
            await f.Root.ReplaceStackAsync(new ShellPageRequest("next")).WaitAsync(RegionFixture.Timeout);
            resume.SetResult();

            // Assert
            (await outcome.Task.WaitAsync(RegionFixture.Timeout)).Should().BeOfType<InvalidOperationException>();
        }
        finally
        {
            blocker.Finish.TrySetResult();
            await f.Window.Session.WhenPagesReleasedAsync().WaitAsync(RegionFixture.Timeout);
        }

        life.IsRemoved.Should().BeTrue();
    }
}
