namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.SessionDisposal.Support;

public sealed class ShutdownQueueTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task Dispose_ReenteredFromFinalSnapshot_WaitsForPageCleanup()
    {
        // Arrange
        await using var fixture = new LifetimeWindow();
        var resource = new PendingRelease();
        var page = new ShellPageContent("owned", Lifetime: resource);
        (await fixture.Session.Navigation.PushAsync(page).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        Task? nested = null;
        fixture.Session.Navigation.Changed += (_, snapshot) =>
        {
            if (snapshot.Section is null)
            {
                nested = fixture.Session.DisposeAsync().AsTask();
            }
        };

        // Act
        var closing = fixture.Session.DisposeAsync().AsTask();
        try
        {
            await resource.Started.Task.WaitAsync(_timeout);

            // Assert
            nested.Should().NotBeNull();
            nested!.IsCompleted.Should().BeFalse();
        }
        finally
        {
            resource.Finish.TrySetResult();
            await closing.WaitAsync(_timeout);
        }

        await nested.WaitAsync(_timeout);
        resource.Calls.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Dispose_ConcurrentWorkersAndWindowClose_ShareCleanup()
    {
        // Arrange
        await using var fixture = new LifetimeWindow();
        var session = fixture.Session;
        var resource = new PendingRelease();
        var page = new ShellPageContent("owned", Lifetime: resource);
        (await session.Navigation.PushAsync(page).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);

        // Act
        var workers = Task.WhenAll(Enumerable.Range(0, 4)
            .Select(_ => Task.Run(async () => await session.DisposeAsync(), TestContext.Current.CancellationToken)));
        try
        {
            await resource.Started.Task.WaitAsync(_timeout);
            fixture.Window.Close();

            // Assert
            workers.IsCompleted.Should().BeFalse();
        }
        finally
        {
            resource.Finish.TrySetResult();
        }

        await workers.WaitAsync(_timeout);
        resource.Calls.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Dispose_AfterShutdown_DoesNotRequireAnotherDispatcherTurn()
    {
        // Arrange
        await using var fixture = new LifetimeWindow();
        var session = fixture.Session;
        await session.DisposeAsync().AsTask().WaitAsync(_timeout);

        // Act
        var completed = await Task.Run(() => session.DisposeAsync().IsCompletedSuccessfully,
            TestContext.Current.CancellationToken).WaitAsync(_timeout);

        // Assert
        completed.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Dispose_WindowAlreadyClosed_WaitsForTheSameCleanupAndReportsItsFailureOnce()
    {
        // Arrange
        await using var fixture = new LifetimeWindow();
        var resource = new PendingRelease();
        var failure = new InvalidOperationException();
        var errors = new List<Exception>();
        fixture.Session.PageCleanupFailed += (_, error) => errors.Add(error);
        var page = new ShellPageContent("owned", Lifetime: resource);
        (await fixture.Session.Navigation.PushAsync(page).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);

        // Act
        fixture.Window.Close();
        var closing = Task.WhenAll(fixture.Session.DisposeAsync().AsTask(), fixture.Session.DisposeAsync().AsTask());
        try
        {
            await resource.Started.Task.WaitAsync(_timeout);
            closing.IsCompleted.Should().BeFalse();
        }
        finally
        {
            resource.Finish.TrySetException(failure);
        }

        // Assert
        await closing.WaitAsync(_timeout);
        errors.Should().Equal(failure);
        resource.Calls.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task Pop_InterruptedDuringNativeGuard_NeverRemovesThePage(bool closeWindow, bool reset)
    {
        // Arrange
        await using var fixture = new LifetimeWindow();
        fixture.Section.Id = "main";
        var nav = fixture.Session.Navigation;
        (await nav.PushAsync(new ShellPageRequest("draft")).WaitAsync(_timeout)).Should()
            .Be(NavigationResult.Completed);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var original = fixture.Section.NavigationStack.ToArray();
        fixture.Section.CurrentPage!.Navigating += async _ =>
        {
            entered.SetResult();
            await release.Task;
        };
        using var cancel = new CancellationTokenSource();

        // Act
        var token = closeWindow ? default : cancel.Token;
        var operation = reset
            ? nav.ResetSectionAsync(new ShellSectionId("main"), token)
            : nav.GoBackAsync(token);
        try
        {
            await entered.Task.WaitAsync(_timeout);
            if (closeWindow)
            {
                fixture.Window.Close();
            }
            else
            {
                await cancel.CancelAsync();
            }
        }
        finally
        {
            release.TrySetResult();
        }

        // Assert
        if (closeWindow)
        {
            (await operation.WaitAsync(_timeout)).Should().Be(NavigationResult.HostUnavailable);
        }
        else
        {
            var observe = async () => await operation.WaitAsync(_timeout);
            await observe.Should().ThrowAsync<OperationCanceledException>();
        }

        fixture.Section.NavigationStack.Should().Equal(original);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Close_BlockedNativeGuard_EndsQueuedNavigationWithoutRunningFactories(bool closeWindow)
    {
        // Arrange
        await using var fixture = new LifetimeWindow();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var invoked = 0;
        var root = fixture.Section.CurrentPage!;
        root.Navigating += async _ =>
        {
            entered.TrySetResult();
            await release.Task;
        };
        var nav = fixture.Session.Navigation;
        var pending = nav.PushAsync(new ShellPageRequest("blocked"));
        await entered.Task.WaitAsync(_timeout);
        var queued = nav.PushAsync(new ShellPageRequest(_ =>
        {
            invoked++;
            return ValueTask.FromResult(new ShellPageContent("queued"));
        }));
        var back = nav.GoBackAsync();
        var select = nav.SelectSectionAsync(new ShellSectionId("other"));

        // Act
        try
        {
            if (closeWindow)
            {
                fixture.Window.Close();
            }

            var first = fixture.Session.DisposeAsync().AsTask();
            var second = fixture.Session.DisposeAsync().AsTask();
            await Task.WhenAll(first, second).WaitAsync(_timeout);
            var results = await Task.WhenAll(queued, back, select).WaitAsync(_timeout);

            // Assert
            results.Should().OnlyContain(result => result == NavigationResult.HostUnavailable);
            pending.IsCompleted.Should().BeFalse();
            invoked.Should().Be(0);
        }
        finally
        {
            release.TrySetResult();
            await pending.WaitAsync(_timeout);
        }

        (await pending).Should().Be(NavigationResult.HostUnavailable);
        fixture.Section.NavigationStack.Should().Equal(root);
    }

    [AvaloniaFact]
    public async Task Cancel_QueuedPush_CancelsOnlyThatCallerAndAllowsNextRequest()
    {
        // Arrange
        await using var fixture = new LifetimeWindow();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var nav = fixture.Session.Navigation;
        var pending = nav.PushAsync(new ShellPageRequest(async token =>
        {
            entered.TrySetResult();
            await release.Task.WaitAsync(token);
            return new ShellPageContent("first");
        }));
        await entered.Task.WaitAsync(_timeout);
        using var cancel = new CancellationTokenSource();
        var queued = nav.PushAsync(new ShellPageRequest("cancelled"), cancel.Token);
        var next = nav.PushAsync(new ShellPageRequest("next"));

        // Act
        try
        {
            await cancel.CancelAsync();
            var observe = async () => await queued.WaitAsync(_timeout);
            (await observe.Should().ThrowAsync<OperationCanceledException>()).Which.CancellationToken
                .Should().Be(cancel.Token);
            next.IsCompleted.Should().BeFalse();
        }
        finally
        {
            release.TrySetResult();
        }

        // Assert
        var results = await Task.WhenAll(pending, next).WaitAsync(_timeout);
        results.Should().Equal(NavigationResult.Completed, NavigationResult.Completed);
        fixture.Section.StackDepth.Should().Be(3);
        nav.Current.CurrentContent.Should().Be("next");
    }
}
