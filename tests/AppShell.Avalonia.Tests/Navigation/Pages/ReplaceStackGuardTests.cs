namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Controls;

public sealed class ReplaceStackGuardTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReplaceStack_AsyncGuardSeesCallerCancellation(bool hidden)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        using var cancel = new CancellationTokenSource();
        var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var checks = 0;
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("draft", CanLeaveAsync: token =>
            {
                if (++checks == (hidden ? 2 : 1))
                {
                    entered.SetResult(token);
                    return WaitForDecisionAsync(token);
                }

                return ValueTask.FromResult(true);
            }))));
        if (hidden)
        {
            await fixture.Section.PushAsync(new ContentPage());
        }

        var original = fixture.Section.NavigationStack.ToArray();

        // Act
        var opening = fixture.Session.StackNavigation.ReplaceStackAsync(new ShellPageRequest("next"), cancel.Token);
        var guardToken = await entered.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
        await cancel.CancelAsync();
        resume.SetResult();
        Func<Task> open = () => opening.WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await open.Should().ThrowAsync<OperationCanceledException>();
        guardToken.IsCancellationRequested.Should().BeTrue();
        fixture.Section.NavigationStack.Should().Equal(original);
        (await fixture.Session.StackNavigation.ReplaceStackAsync(new ShellPageRequest("retry"))
            .WaitAsync(PageScopeNavigationFixture.Timeout)).Should().Be(NavigationResult.Completed);

        async ValueTask<bool> WaitForDecisionAsync(CancellationToken token)
        {
            await resume.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
            token.ThrowIfCancellationRequested();
            return true;
        }
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReplaceStack_ChecksEveryPageOnceFromTopToRoot(bool allowRoot)
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var section = fixture.Section;
        var root = section.CurrentPage!;
        var draft = new ContentPage();
        var attachment = new ContentPage();
        var checks = new List<Page>();
        var draftLifetime = new PageScopeNavigationTrackingLifetime();
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(draft, Lifetime: draftLifetime, CanLeaveAsync: _ =>
            {
                checks.Add(draft);
                return ValueTask.FromResult(true);
            }))));
        await section.PushAsync(attachment);
        checks.Clear();
        AppShell.SetCanLeaveCommand(attachment, new SectionLeaveCommand(request =>
        {
            checks.Add(attachment);
            request.Allow();
        }));
        AppShell.SetCanLeaveCommand(root, new SectionLeaveCommand(request =>
        {
            checks.Add(root);
            if (allowRoot)
            {
                request.Allow();
            }
            else
            {
                request.Deny();
            }
        }));
        var target = new ContentPage();
        var targetLifetime = new PageScopeNavigationTrackingLifetime();

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceStackAsync(new ShellPageRequest(_ =>
                ValueTask.FromResult(new ShellPageContent(target, Lifetime: targetLifetime))))
            .WaitAsync(PageScopeNavigationFixture.Timeout);
        await fixture.Session.WhenPagesReleasedAsync().WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        checks.Should().Equal(attachment, draft, root);
        result.Should().Be(allowRoot ? NavigationResult.Completed : NavigationResult.Rejected);
        Page[] expected = allowRoot ? [target] : [root, draft, attachment];
        section.NavigationStack.Should().Equal(expected);
        draftLifetime.Released.Should().Be(allowRoot);
        targetLifetime.Released.Should().Be(!allowRoot);
    }

    [AvaloniaFact]
    public async Task ReplaceStack_HiddenFactoryGuardDenies_SkipsCommandAndLowerPages()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var section = fixture.Section;
        var root = section.CurrentPage!;
        var guarded = new ContentPage();
        var decisions = new Queue<bool>([true, false]);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(guarded, CanLeaveAsync: _ => ValueTask.FromResult(decisions.Dequeue())))));
        var top = new ContentPage();
        await section.PushAsync(top);
        var unexpected = new SectionLeaveCommand(_ => throw new InvalidOperationException());
        AppShell.SetCanLeaveCommand(guarded, unexpected);
        AppShell.SetCanLeaveCommand(root, unexpected);

        // Act
        var result = await fixture.Session.StackNavigation.ReplaceStackAsync(new ShellPageRequest("next"))
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        section.NavigationStack.Should().Equal(root, guarded, top);
    }

    [AvaloniaFact]
    public async Task ReplaceStack_CancelHiddenDeferral_PreservesStackAndAllowsRetry()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var root = fixture.Section.CurrentPage!;
        var top = new ContentPage();
        await fixture.Section.PushAsync(top);
        using var cancel = new CancellationTokenSource();
        var entered = new TaskCompletionSource<IDisposable>(TaskCreationOptions.RunContinuationsAsynchronously);
        AppShell.SetCanLeaveCommand(root,
            new SectionLeaveCommand(request => { entered.SetResult(request.GetDeferral()); }));
        var navigation = fixture.Session.StackNavigation;

        // Act
        var opening = navigation.ReplaceStackAsync(new ShellPageRequest("next"), cancel.Token);
        using var pending = await entered.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
        await cancel.CancelAsync();
        Func<Task> open = () => opening.WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await open.Should().ThrowAsync<OperationCanceledException>();
        fixture.Section.NavigationStack.Should().Equal(root, top);

        AppShell.SetCanLeaveCommand(root, null);
        (await navigation.ReplaceStackAsync(new ShellPageRequest("retry"))
                .WaitAsync(PageScopeNavigationFixture.Timeout))
            .Should().Be(NavigationResult.Completed);
        fixture.Section.StackDepth.Should().Be(1);
    }
}
