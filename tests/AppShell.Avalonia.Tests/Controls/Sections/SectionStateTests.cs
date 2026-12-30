namespace AppShell.Avalonia.Tests.Controls.Sections;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.Sections.Support;

public sealed class SectionStateTests
{
    [AvaloniaFact]
    public async Task SameFactory_TwoWindows_RestoresOnlyEachRootStateOnAFreshViewModel()
    {
        var request = new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(new ContentPage { DataContext = new FilterViewModel() })));
        var left = Section(request);
        var right = Section(request);
        await using var a = new SectionActivationFixture(SectionActivationFixture.EagerSection(), left);
        await using var b = new SectionActivationFixture(SectionActivationFixture.EagerSection(), right);
        var first = await Open(a, left);
        var other = await Open(b, right);
        first.Filter = "pending";
        other.Filter = "complete";
        await a.Session.Navigation.PushAsync(new ShellPageRequest("detail"));
        await Leave(a);
        await Leave(b);
        Assert.Empty(left.NavigationStack);
        Assert.Empty(right.NavigationStack);
        var second = await Open(a, left);
        Assert.NotSame(first, second);
        Assert.Equal("pending", second.Filter);
        Assert.Single(left.NavigationStack);
        Assert.Equal("complete", (await Open(b, right)).Filter);
    }

    [AvaloniaFact]
    public async Task RefusedLeave_KeepsTheSameView_AndChangingTheFactoryDropsOldState()
    {
        var allowed = false;
        var section = Section(new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(
            new ContentPage { DataContext = new FilterViewModel() },
            CanLeaveAsync: _ => ValueTask.FromResult(allowed)))));
        await using var window = new SectionActivationFixture(SectionActivationFixture.EagerSection(), section);
        var first = await Open(window, section);
        first.Filter = "temporary";
        Assert.Equal(NavigationResult.Rejected,
            await window.Session.Navigation.SelectSectionAsync(new ShellSectionId("main")));
        Assert.Same(first, section.CurrentPage!.DataContext);
        allowed = true;
        await Leave(window);
        section.RootPageRequest = new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(new ContentPage { DataContext = new FilterViewModel() })));
        Assert.Empty((await Open(window, section)).Filter);
    }

    private static ShellSection Section(ShellPageRequest request)
    {
        var section = new ShellSection
            { Id = "filter", RootPageRequest = request, Retention = SectionRetention.ReleaseOnLeave };
        section.KeepState<string>(static page => (FilterViewModel)page.DataContext!);
        return section;
    }

    private static async Task<FilterViewModel> Open(SectionActivationFixture window, ShellSection section)
    {
        Assert.Equal(NavigationResult.Completed,
            await window.Session.Navigation.SelectSectionAsync(new ShellSectionId("filter")));
        return Assert.IsType<FilterViewModel>(section.CurrentPage!.DataContext);
    }

    private static async Task Leave(SectionActivationFixture window) =>
        Assert.Equal(NavigationResult.Completed,
            await window.Session.Navigation.SelectSectionAsync(new ShellSectionId("main")));
}
