namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Results;

public sealed class ReplaceStackLifetimeTests
{
    [AvaloniaFact]
    public async Task ReplaceStack_ClosesResultsAndLifecyclesAndReleasesEveryOldLifetime()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var navigation = fixture.Session.Navigation;
        var editor = new ContentPage();
        var life = new ShellLifecycle();
        AppShell.SetLifecycle(editor, life);
        var editorLifetime = new PageScopeNavigationTrackingLifetime();
        var previewLifetime = new PageScopeNavigationTrackingLifetime();
        var opened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        editor.NavigatedTo += (_, _) => opened.TrySetResult();
        var resultTask = fixture.Session.PageResults.PushForResultAsync<int, string>(42, _ =>
            new ShellPageContent(editor, Lifetime: editorLifetime));
        await opened.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
        await navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("preview", Lifetime: previewLifetime))));
        var events = new List<ShellNavigationEvent>();
        using var sub = fixture.Session.NavigationEvents.Subscribe<ShellNavigationEvent>(events.Add);

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceStackAsync(new ShellPageRequest("next"));
        await fixture.Session.WhenPagesReleasedAsync().WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        life.IsRemoved.Should().BeTrue();
        editorLifetime.Released.Should().BeTrue();
        previewLifetime.Released.Should().BeTrue();
        (await resultTask.WaitAsync(PageScopeNavigationFixture.Timeout)).Should()
            .BeOfType<ShellPageResult<string>.Closed>().Which.Reason.Should().Be(ShellPageDismissal.Dismissed);
        events.Select(item => item.GetType()).Should()
            .Equal(typeof(PageReplaced), typeof(PageRemoved), typeof(PageRemoved));
    }

    [AvaloniaFact]
    public async Task ReplaceStack_TopGuardPending_CancellationPreservesAllEntries()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var top = new ContentPage();
        IDisposable? pending = null;
        AppShell.SetCanLeaveCommand(top, new SectionLeaveCommand(request =>
        {
            pending = request.GetDeferral();
            entered.SetResult();
        }));
        await fixture.Section.PushAsync(top);
        var before = fixture.Section.NavigationStack.ToArray();
        using var cancel = new CancellationTokenSource();

        // Act
        var replacing = fixture.Session.StackNavigation.ReplaceStackAsync(new ShellPageRequest("next"), cancel.Token);
        try
        {
            await entered.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
            await cancel.CancelAsync();

            // Assert
            Func<Task> wait = () => replacing.WaitAsync(PageScopeNavigationFixture.Timeout);
            await wait.Should().ThrowAsync<OperationCanceledException>();
            fixture.Section.NavigationStack.Should().Equal(before);
        }
        finally
        {
            pending?.Dispose();
        }
    }

    [AvaloniaFact]
    public async Task ReplaceStack_DoesNotDiscardPagesPushedWhileTheFactoryWasRunning()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gate = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var lifetime = new PageScopeNavigationTrackingLifetime();
        var request = new ShellPageRequest(_ =>
        {
            started.SetResult();
            return new ValueTask<ShellPageContent>(gate.Task);
        });
        var replacing = fixture.Session.StackNavigation.ReplaceStackAsync(request);
        await started.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
        var added = new ContentPage();

        // Act
        await fixture.Section.PushAsync(added);
        gate.SetResult(new ShellPageContent("next", Lifetime: lifetime));
        var result = await replacing.WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        fixture.Section.CurrentPage.Should().BeSameAs(added);
        fixture.Section.StackDepth.Should().Be(2);
        await fixture.Session.WhenPagesReleasedAsync().WaitAsync(PageScopeNavigationFixture.Timeout);
        lifetime.Released.Should().BeTrue();
    }
}
