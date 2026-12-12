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
    private static ShellPageOptions Protected => new()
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
    public async Task Join_DoesNotCrossAnInterveningSectionSelection(bool switchByPush)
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
                { Options = new ShellPageOptions { Section = new ShellSectionId("other") } })
            : fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId("other"));
        var next = fixture.Session.Navigation.PushAsync(request);
        release.SetResult();
        await Task.WhenAll(first, selection, next).WaitAsync(PageScopeNavigationFixture.Timeout);

        fixture.Section.NavigationStack.Should().HaveCount(2);
        fixture.OtherSection.NavigationStack.Should().HaveCount(switchByPush ? 3 : 2);
    }

    [AvaloniaFact]
    public async Task GeneratedLink_AfterOpening_ReusesTheParsedInputInsteadOfTheUriText()
    {
        await using var provider = new ServiceCollection().AddAppShellPages().BuildServiceProvider(true);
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
        await using var provider = new ServiceCollection().AddAppShellPages().BuildServiceProvider(true);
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
