namespace AppShell.Avalonia.Tests.Navigation.Session;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class WindowNavigationTests
{
    [AvaloniaFact]
    public async Task Join_AnotherWindowAlreadyOpeningKey_AwaitsTheSameOperation()
    {
        // Arrange
        await using var a = new PageScopeNavigationFixture();
        await using var b = new PageScopeNavigationFixture();
        using var timeout = new CancellationTokenSource(PageScopeNavigationFixture.Timeout);
        var token = timeout.Token;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var request = new ShellPageRequest(async ct =>
        {
            started.SetResult();
            await release.Task.WaitAsync(ct);
            return new ShellPageContent("shared");
        }) { Options = PageOptions.JoinDuplicates(7) };
        var original = b.Session.Navigation.PushAsync(request, token);
        await started.Task.WaitAsync(token);
        var joined = NavigationResult.Unspecified;

        // Act
        await a.Session.Navigation.PushAsync(new ShellPageRequest(async ct =>
        {
            var other = b.Session.Navigation.PushAsync(request, ct);
            release.TrySetResult();
            joined = await other.WaitAsync(ct);
            return new ShellPageContent("caller");
        }), token).WaitAsync(token);

        // Assert
        (await original.WaitAsync(token)).Should().Be(NavigationResult.Completed);
        joined.Should().Be(NavigationResult.Completed);
        b.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AwaitResult_ClosingGuardCannotQueueBehindTheCaller(bool typed)
    {
        // Arrange
        await using var a = new PageScopeNavigationFixture(maxPending: 0);
        await using var b = new PageScopeNavigationFixture();
        using var timeout = new CancellationTokenSource(PageScopeNavigationFixture.Timeout);
        var token = timeout.Token;
        var opened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var backEdge = NavigationResult.Unspecified;
        var picker = new ContentPage();
        picker.Navigating += async _ =>
        {
            backEdge = await a.Session.Navigation.PushAsync(new ShellPageRequest("cycle"), token).WaitAsync(token);
        };
        var target = ShellPageTarget<int, int>.Create((_, context) => context, _ => picker);
        var outer = a.Session.Navigation.PushAsync(new ShellPageRequest(async ct =>
        {
            var answer = typed
                ? b.Session.Navigation.PushForResultAsync(target, 1, ct)
                : b.Session.Navigation.PushForResultAsync<int, int>(1, _ => new ShellPageContent(picker), ct);
            opened.SetResult();
            return new ShellPageContent(await answer.WaitAsync(ct));
        }), token);
        await opened.Task.WaitAsync(token);
        await b.Session.Navigation.SelectSectionAsync(new("main"), token).WaitAsync(token);

        // Act
        var closed = await b.Session.Navigation.GoBackAsync(token).WaitAsync(token);

        // Assert
        closed.Should().Be(NavigationResult.Completed);
        (await outer.WaitAsync(token)).Should().Be(NavigationResult.Completed);
        a.Session.Navigation.Current.CurrentContent.Should().BeOfType<ShellPageResult<int>.Closed>();
        backEdge.Should().Be(NavigationResult.Rejected);
    }

    [AvaloniaFact]
    public async Task CancelWhileWaiting_OppositeDirectionCanRunAgain()
    {
        // Arrange
        await using var a = new PageScopeNavigationFixture();
        await using var b = new PageScopeNavigationFixture();
        using var timeout = new CancellationTokenSource(PageScopeNavigationFixture.Timeout);
        var token = timeout.Token;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var reverse = NavigationResult.Unspecified;
        var first = b.Session.Navigation.PushAsync(new ShellPageRequest(async ct =>
        {
            started.SetResult();
            await release.Task.WaitAsync(ct);
            reverse = await a.Session.Navigation.PushAsync(new ShellPageRequest("reverse"), ct).WaitAsync(ct);
            return new ShellPageContent("first");
        }), token);
        await started.Task.WaitAsync(token);

        // Act
        var second = await a.Session.Navigation.PushAsync(new ShellPageRequest(async ct =>
        {
            using var cancel = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var queued = b.Session.Navigation.PushAsync(new ShellPageRequest("cancelled"), cancel.Token);
            cancel.Cancel();
            Func<Task> wait = () => queued.WaitAsync(ct);
            await wait.Should().ThrowAsync<OperationCanceledException>();
            return new ShellPageContent("second");
        }), token).WaitAsync(token);
        release.SetResult();

        // Assert
        second.Should().Be(NavigationResult.Completed);
        (await first.WaitAsync(token)).Should().Be(NavigationResult.Completed);
        reverse.Should().Be(NavigationResult.Completed);
        b.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaTheory]
    [InlineData(1, false, NavigationResult.Completed)]
    [InlineData(1, true, NavigationResult.Completed)]
    [InlineData(0, false, NavigationResult.QueueFull)]
    public async Task FromFactory_IndependentBusyWindow_RespectsDestinationQueue(int limit, bool keyed,
        NavigationResult expected)
    {
        // Arrange
        await using var a = new PageScopeNavigationFixture();
        await using var b = new PageScopeNavigationFixture(maxPending: limit);
        using var timeout = new CancellationTokenSource(PageScopeNavigationFixture.Timeout);
        var token = timeout.Token;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = b.Session.Navigation.PushAsync(new ShellPageRequest(async ct =>
        {
            started.SetResult();
            await release.Task.WaitAsync(ct);
            return new ShellPageContent("first");
        }), token);
        await started.Task.WaitAsync(token);
        var status = NavigationResult.Unspecified;

        // Act
        var outer = await a.Session.Navigation.PushAsync(new ShellPageRequest(async ct =>
        {
            var second = b.Session.Navigation.PushAsync(new ShellPageRequest("second")
            {
                Options = keyed ? PageOptions.JoinDuplicates(2) : null
            }, ct);
            release.TrySetResult();
            status = await second.WaitAsync(ct);
            return new ShellPageContent("outer");
        }), token).WaitAsync(token);

        // Assert
        (await first.WaitAsync(token)).Should().Be(NavigationResult.Completed);
        outer.Should().Be(NavigationResult.Completed);
        status.Should().Be(expected);
        b.Session.Navigation.Current.CurrentContent.Should().Be(limit == 0 ? "first" : "second");
    }

    [AvaloniaFact]
    public async Task FromFactory_ConcurrentWindowCycle_RefusesOnlyTheClosingEdge()
    {
        // Arrange
        await using var a = new PageScopeNavigationFixture();
        await using var b = new PageScopeNavigationFixture();
        using var timeout = new CancellationTokenSource(PageScopeNavigationFixture.Timeout);
        var token = timeout.Token;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var backEdge = NavigationResult.Unspecified;
        var forward = NavigationResult.Unspecified;
        var first = b.Session.Navigation.PushAsync(new ShellPageRequest(async ct =>
        {
            started.SetResult();
            await waiting.Task.WaitAsync(ct);
            backEdge = await a.Session.Navigation.PushAsync(new ShellPageRequest("cycle"), ct).WaitAsync(ct);
            return new ShellPageContent("first");
        }), token);
        await started.Task.WaitAsync(token);

        // Act
        var second = a.Session.Navigation.PushAsync(new ShellPageRequest(async ct =>
        {
            var pending = b.Session.Navigation.PushAsync(new ShellPageRequest("second"), ct);
            waiting.SetResult();
            forward = await pending.WaitAsync(ct);
            return new ShellPageContent("outer");
        }), token);
        var results = await Task.WhenAll(first, second).WaitAsync(token);

        // Assert
        results.Should().Equal(NavigationResult.Completed, NavigationResult.Completed);
        backEdge.Should().Be(NavigationResult.Rejected);
        forward.Should().Be(NavigationResult.Completed);
        a.Section.StackDepth.Should().Be(2);
        b.Section.StackDepth.Should().Be(3);
    }
}
