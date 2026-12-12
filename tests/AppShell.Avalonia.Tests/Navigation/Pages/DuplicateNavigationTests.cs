namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class DuplicateNavigationTests
{
    private static ShellPageOptions Options(int key, ShellPageDuplicatePolicy policy = ShellPageDuplicatePolicy.Join) =>
        new() { Key = new ShellPageKey(key), DuplicatePolicy = policy };

    [AvaloniaFact]
    public async Task Join_WhileQueued_SharesOnlyMatchingOpeningsAndAllowsRetry()
    {
        await using var fixture = new PageScopeNavigationFixture();
        var transition = new PageScopeNavigationPausedTransition();
        var busy = fixture.Session.Navigation.PushAsync(new ShellPageRequest("busy")
        {
            Options = new ShellPageOptions { Transitions = new ShellPageTransitions(transition, null) }
        });
        var calls = 0;
        var request = new ShellPageRequest(_ =>
        {
            calls++;
            return ValueTask.FromResult(new ShellPageContent(new ContentPage()));
        }) { Options = Options(5) };

        Task<NavigationResult> first;
        Task<NavigationResult> second;
        Task<NavigationResult> different;
        try
        {
            await transition.Started.WaitAsync(PageScopeNavigationFixture.Timeout);
            first = fixture.Session.Navigation.PushAsync(request);
            second = fixture.Session.Navigation.PushAsync(
                new ShellPageRequest(_ => throw new InvalidOperationException())
                    { Options = Options(5) });
            different = fixture.Session.Navigation.PushAsync(new ShellPageRequest("other") { Options = Options(6) });
            calls.Should().Be(0);
        }
        finally
        {
            transition.Finish();
        }

        var results = await Task.WhenAll(busy, first, second, different).WaitAsync(PageScopeNavigationFixture.Timeout);
        results.Should().OnlyContain(status => status == NavigationResult.Completed);
        calls.Should().Be(1);
        fixture.Section.NavigationStack.Should().HaveCount(4);
        (await fixture.Session.Navigation.PushAsync(request)).Should().Be(NavigationResult.Completed);
        calls.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Join_WhileNativeTransitionRuns_DoesNotCancelTheOwnerWhenAWaiterCancels()
    {
        await using var fixture = new PageScopeNavigationFixture();
        var transition = new PageScopeNavigationPausedTransition();
        var first = fixture.Session.Navigation.PushAsync(new ShellPageRequest("first")
        {
            Options = new ShellPageOptions
            {
                Key = new ShellPageKey(1), DuplicatePolicy = ShellPageDuplicatePolicy.Join,
                Transitions = new ShellPageTransitions(transition, null)
            }
        });
        using var lifetime = new CancellationTokenSource();
        try
        {
            await transition.Started.WaitAsync(PageScopeNavigationFixture.Timeout);
            var duplicate = fixture.Session.Navigation.PushAsync(new ShellPageRequest("second")
                { Options = Options(1) }, lifetime.Token);
            lifetime.Cancel();
            Func<Task> wait = () => duplicate.WaitAsync(PageScopeNavigationFixture.Timeout);
            await wait.Should().ThrowAsync<OperationCanceledException>();
            first.IsCompleted.Should().BeFalse();
        }
        finally
        {
            transition.Finish();
        }

        (await first.WaitAsync(PageScopeNavigationFixture.Timeout)).Should().Be(NavigationResult.Completed);
        fixture.Section.NavigationStack.Should().HaveCount(2);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Join_FailureOrCancellation_ReleasesKeyAndPropagatesOutcome(bool cancel)
    {
        await using var fixture = new PageScopeNavigationFixture();
        using var owner = new CancellationTokenSource();
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = fixture.Session.Navigation.PushAsync(new ShellPageRequest(async token =>
        {
            start.TrySetResult();
            await release.Task.WaitAsync(token);
            throw new InvalidOperationException();
        }) { Options = Options(1) }, owner.Token);
        await start.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
        var request = new ShellPageRequest("retry") { Options = Options(1) };
        var duplicate = fixture.Session.Navigation.PushAsync(request);
        if (cancel)
        {
            owner.Cancel();
        }

        release.TrySetResult();
        foreach (var task in new[] { first, duplicate })
        {
            Func<Task> wait = () => task.WaitAsync(PageScopeNavigationFixture.Timeout);
            if (cancel)
            {
                await wait.Should().ThrowAsync<OperationCanceledException>();
            }
            else
            {
                await wait.Should().ThrowAsync<InvalidOperationException>();
            }
        }

        (await fixture.Session.Navigation.PushAsync(request)).Should().Be(NavigationResult.Completed);
        fixture.Section.NavigationStack.Should().HaveCount(2);
    }

    [AvaloniaFact]
    public async Task SameKey_IsolatedByWindowSectionAndOperation()
    {
        await using var first = new PageScopeNavigationFixture();
        await using var second = new PageScopeNavigationFixture();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var opening = first.Session.Navigation.PushAsync(new ShellPageRequest(async token =>
        {
            started.TrySetResult();
            await release.Task.WaitAsync(token);
            return new ShellPageContent("pending");
        }) { Options = Options(1) });
        var request = new ShellPageRequest("other") { Options = Options(1, ShellPageDuplicatePolicy.Reject) };
        Task<NavigationResult> replace;
        Task<NavigationResult> otherSection;
        try
        {
            await started.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
            (await second.Session.Navigation.PushAsync(request).WaitAsync(PageScopeNavigationFixture.Timeout))
                .Should().Be(NavigationResult.Completed);
            replace = first.Session.StackNavigation.ReplaceAsync(request);
            otherSection = first.Session.Navigation.PushAsync(new ShellPageRequest("another")
            {
                Options = new ShellPageOptions
                {
                    Section = new ShellSectionId("other"), Key = new ShellPageKey(1),
                    DuplicatePolicy = ShellPageDuplicatePolicy.Reject
                }
            });
        }
        finally
        {
            release.TrySetResult();
        }

        var results = await Task.WhenAll(opening, replace, otherSection).WaitAsync(PageScopeNavigationFixture.Timeout);
        results.Should().OnlyContain(status => status == NavigationResult.Completed);
        first.OtherSection.NavigationStack.Should().HaveCount(2);
    }

    [AvaloniaFact]
    public async Task Join_WhenLeaveIsDeclined_ConsultsTheGuardOnceAndSharesTheRefusal()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var prompts = 0;
        var guarded = new ContentPage();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(guarded, CanLeaveAsync: token =>
            {
                prompts++;
                entered.TrySetResult();
                return new ValueTask<bool>(decision.Task.WaitAsync(token));
            }))));
        var request = new ShellPageRequest("detail") { Options = Options(5) };

        // Act
        var first = fixture.Session.Navigation.PushAsync(request);
        Task<NavigationResult> duplicate;
        try
        {
            await entered.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
            duplicate = fixture.Session.Navigation.PushAsync(request);
        }
        finally
        {
            decision.TrySetResult(false);
        }

        // Assert
        var results = await Task.WhenAll(first, duplicate).WaitAsync(PageScopeNavigationFixture.Timeout);
        results.Should().Equal(NavigationResult.Rejected, NavigationResult.Rejected);
        prompts.Should().Be(1);
        fixture.Section.CurrentPage.Should().BeSameAs(guarded);
    }

    [AvaloniaFact]
    public async Task ProtectedOpening_WithoutKey_FailsBeforeCreatingContent()
    {
        await using var fixture = new PageScopeNavigationFixture();
        var request = new ShellPageRequest(_ => throw new InvalidOperationException())
        {
            Options = new ShellPageOptions { DuplicatePolicy = ShellPageDuplicatePolicy.Join }
        };
        var navigation = fixture.Session.Navigation;
        Func<Task> open = () => navigation.PushAsync(request);
        await open.Should().ThrowAsync<ArgumentException>();
    }
}
