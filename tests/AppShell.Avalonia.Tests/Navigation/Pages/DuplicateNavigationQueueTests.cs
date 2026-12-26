namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class DuplicateNavigationQueueTests
{
    private static PageOptions Protected => new()
    {
        Key = new ShellPageKey(1),
        DuplicatePolicy = ShellPageDuplicatePolicy.Join
    };

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Join_FromInsideItsOwnFactory_IsRejectedInsteadOfWaitingForItself(bool queueSelection)
    {
        await using var fixture = new PageScopeNavigationFixture();
        var navigation = fixture.Session.Navigation;
        Task<NavigationResult>? selection = null;
        var nested = NavigationResult.Completed;
        var request = new ShellPageRequest(async token =>
        {
            if (queueSelection)
            {
                selection = navigation.SelectSectionAsync(new ShellSectionId("other"), token);
            }

            nested = await navigation.PushAsync(new ShellPageRequest("nested")
                { Options = Protected }, token).WaitAsync(PageScopeNavigationFixture.Timeout);
            return new ShellPageContent("outer");
        }) { Options = Protected };

        var result = await navigation.PushAsync(request);
        if (selection is not null)
        {
            await selection.WaitAsync(PageScopeNavigationFixture.Timeout);
        }

        result.Should().Be(NavigationResult.Completed);
        nested.Should().Be(NavigationResult.Rejected);
        fixture.Section.NavigationStack.Should().HaveCount(2);
    }

    [AvaloniaTheory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(2, true)]
    [InlineData(1, false, true)]
    [InlineData(2, false, true)]
    [InlineData(2, true, true)]
    public async Task Join_CanceledQueuedSelections_KeepTheOriginalOpening(int count, bool reverse,
        bool queuedBehind = false)
    {
        await using var fixture = new PageScopeNavigationFixture();
        fixture.Section.PageTransition = null;
        var navigation = fixture.Session.Navigation;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var request = new ShellPageRequest(async token =>
        {
            calls++;
            started.TrySetResult();
            await release.Task.WaitAsync(token);
            return new ShellPageContent(new ContentPage());
        }) { Options = Protected };

        var first = navigation.PushAsync(request);
        await started.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
        using var earlier = new CancellationTokenSource();
        using var later = new CancellationTokenSource();
        var section = new ShellSectionId("other");
        var selections = new List<(CancellationTokenSource Source, Task<NavigationResult> Selection)>
        {
            (earlier, navigation.SelectSectionAsync(section, earlier.Token))
        };
        if (count == 2)
        {
            selections.Add((later, navigation.SelectSectionAsync(section, later.Token)));
        }

        // Use a different key to hold the gate when the opening itself follows the selections.
        var detail = queuedBehind
            ? new ShellPageRequest("detail") { Options = Protected with { Key = new ShellPageKey(2) } }
            : request;
        var opening = queuedBehind ? navigation.PushAsync(detail) : first;
        if (reverse)
        {
            selections.Reverse();
        }

        foreach (var (source, selection) in selections)
        {
            source.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => selection);
        }

        var repeated = navigation.PushAsync(detail);
        release.SetResult();
        var results = await Task.WhenAll(first, opening, repeated).WaitAsync(PageScopeNavigationFixture.Timeout);

        results.Should().OnlyContain(result => result == NavigationResult.Completed);
        calls.Should().Be(1);
        fixture.Section.NavigationStack.Should().HaveCount(queuedBehind ? 3 : 2);
        fixture.OtherSection.NavigationStack.Should().HaveCount(1);
    }

    [AvaloniaFact]
    public async Task Join_QueuedAfterSectionSelection_MatchesTheActualDestination()
    {
        await using var fixture = new PageScopeNavigationFixture();
        fixture.OtherSection.PageTransition = null;
        var selecting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowSelection = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await fixture.Session.Navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("origin", CanLeaveAsync: token =>
            {
                selecting.TrySetResult();
                return new ValueTask<bool>(allowSelection.Task.WaitAsync(token));
            }))));
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var request = new ShellPageRequest(async token =>
        {
            started.TrySetResult();
            await release.Task.WaitAsync(token);
            return new ShellPageContent(new ContentPage());
        }) { Options = Protected };

        var selection = fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));
        await selecting.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
        var first = fixture.Session.Navigation.PushAsync(request);
        allowSelection.SetResult(true);
        await selection.WaitAsync(PageScopeNavigationFixture.Timeout);
        await started.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
        var repeated = fixture.Session.Navigation.PushAsync(request);
        release.SetResult();
        await Task.WhenAll(first, repeated).WaitAsync(PageScopeNavigationFixture.Timeout);

        fixture.OtherSection.NavigationStack.Should().HaveCount(2);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task Join_DoesNotCrossAnInterveningSectionSelection(bool switchByPush, bool cancelNext = false)
    {
        await using var fixture = new PageScopeNavigationFixture();
        fixture.OtherSection.PageTransition = null;
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var request = new ShellPageRequest(async token =>
        {
            started.TrySetResult();
            await release.Task.WaitAsync(token);
            return new ShellPageContent(new ContentPage());
        }) { Options = Protected };

        var first = fixture.Session.Navigation.PushAsync(request);
        await started.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
        var selection = switchByPush
            ? fixture.Session.Navigation.PushAsync(new ShellPageRequest("switch")
                { Options = new PageOptions { Section = new ShellSectionId("other") } })
            : fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));
        Task<NavigationResult>? queued = null;
        if (cancelNext)
        {
            using var cancel = new CancellationTokenSource();
            var returning = fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"), cancel.Token);
            queued = fixture.Session.Navigation.PushAsync(request);
            cancel.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => returning);
        }

        var next = fixture.Session.Navigation.PushAsync(request);
        release.SetResult();
        await Task.WhenAll(first, selection, next).WaitAsync(PageScopeNavigationFixture.Timeout);
        if (queued is not null)
        {
            (await queued.WaitAsync(PageScopeNavigationFixture.Timeout)).Should().Be(NavigationResult.Completed);
        }

        fixture.Section.NavigationStack.Should().HaveCount(2);
        fixture.OtherSection.NavigationStack.Should().HaveCount(switchByPush ? 3 : 2);
    }

    [AvaloniaFact]
    public async Task GeneratedLink_AfterOpening_ReusesTheParsedInputInsteadOfTheUriText()
    {
        await using var provider = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(provider);
        (await window.Navigation.OpenAsync(new Uri("store://flight/41"))).Should().Be(NavigationResult.Completed);
        var original = window.Section.CurrentPage;

        (await window.Navigation.OpenAsync(new Uri("store://flight/041"))).Should().Be(NavigationResult.Completed);

        window.Section.NavigationStack.Should().HaveCount(2);
        window.Section.CurrentPage.Should().BeSameAs(original);
    }

    [AvaloniaFact]
    public async Task GeneratedLink_ArrayInput_UsesTheSameKeyAcrossParses()
    {
        await using var provider = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(provider);
        var transition = new PageScopeNavigationPausedTransition();
        window.Section.PageTransition = transition;
        var uri = new Uri($"/catalog/{Guid.NewGuid()}/42?tag=a&tag=b", UriKind.Relative);
        var first = window.Navigation.OpenAsync(uri);
        Task<NavigationResult> duplicate;
        try
        {
            await transition.Started.WaitAsync(PageScopeNavigationFixture.Timeout);
            duplicate = window.Navigation.OpenAsync(new Uri(uri.OriginalString, UriKind.Relative));
        }
        finally
        {
            transition.Finish();
        }

        await Task.WhenAll(first, duplicate).WaitAsync(PageScopeNavigationFixture.Timeout);
        window.Section.NavigationStack.Should().HaveCount(2);
    }
}
