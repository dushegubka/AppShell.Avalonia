namespace AppShell.Avalonia.Tests.Navigation.State;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Groups;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.State;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class RestoreCompatibilityTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(6);

    [AvaloniaFact]
    public async Task Restore_RemovedUnusedSection_RestoresRemainingHistory()
    {
        // Arrange
        var codec = new IdentityCodec();
        await using var first = new PageScopeNavigationFixture();
        await first.Session.Navigation.PushAsync(AppShellPages.RegionMessage, 47).WaitAsync(_timeout);
        var saved = await first.Session.CaptureAsync(codec).WaitAsync(_timeout);
        await using var next = new PageScopeNavigationFixture();
        next.Shell.Items.Remove(next.OtherSection);
        next.Session.RegisterRestorablePages();

        // Act
        var result = await next.Session.RestoreAsync(saved, codec).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.Completed);
        next.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Restore_RemovedSectionWithHistory_FailsBeforeOpeningAnyPage()
    {
        // Arrange
        var codec = new IdentityCodec();
        await using var first = new PageScopeNavigationFixture();
        await first.Session.Navigation.PushAsync(AppShellPages.RegionMessage, 47).WaitAsync(_timeout);
        var saved = await first.Session.CaptureAsync(codec).WaitAsync(_timeout);
        var sections = new Dictionary<string, IReadOnlyList<PageState<object>>>(saved.Sections)
        {
            ["other"] = saved.Sections["main"]
        };
        await using var next = new PageScopeNavigationFixture();
        next.Shell.Items.Remove(next.OtherSection);
        next.Session.RegisterRestorablePages();

        // Act
        var result = await next.Session.RestoreAsync(saved with { Sections = sections }, codec).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.UnknownSection);
        next.Section.StackDepth.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(ShellPageReuse.ReuseCurrent)]
    [InlineData(ShellPageReuse.PopToExisting)]
    public async Task Restore_KeyProjectedFromInput_ReusesRestoredInstance(ShellPageReuse reuse)
    {
        // Arrange
        var codec = new IdentityCodec();
        var target = AppShellPages.RegionMessage;
        var options = PageOptions.ReuseExisting((42, 7)) with { Reuse = reuse };
        await using var first = new PageScopeNavigationFixture();
        await first.Session.Navigation.PushAsync(target, 42, options).WaitAsync(_timeout);
        var saved = await first.Session.CaptureAsync(codec).WaitAsync(_timeout);
        await using var next = new PageScopeNavigationFixture();
        next.Session.RegisterRestorablePages();
        next.Session.RegisterForRestore(target, static id => (id, 7));
        await next.Session.RestoreAsync(saved, codec).WaitAsync(_timeout);
        var restored = next.Section.CurrentPage;
        if (reuse == ShellPageReuse.PopToExisting)
        {
            await next.Session.Navigation.PushAsync(target, 55).WaitAsync(_timeout);
        }

        // Act
        var result = await next.Session.Navigation.PushAsync(target, 42, options).WaitAsync(_timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        next.Section.CurrentPage.Should().BeSameAs(restored);
        next.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Restore_ProjectedKeyDoesNotReuseAnotherGroupsPage()
    {
        // Arrange
        var codec = new IdentityCodec();
        var target = AppShellPages.RegionMessage;
        var options = PageOptions.ReuseExisting(42);
        await using var first = new PageScopeNavigationFixture();
        await first.Session.Navigation.PushAsync(target, 42, options).WaitAsync(_timeout);
        var grouped = options with { Group = new ShellPageGroup() };
        await first.Session.Navigation.PushAsync(target, 42, grouped).WaitAsync(_timeout);
        var saved = await first.Session.CaptureAsync(codec).WaitAsync(_timeout);
        await using var next = new PageScopeNavigationFixture();
        next.Session.RegisterForRestore(target, static id => id);
        next.Session.RegisterRestorablePages();
        var restored = await next.Session.RestoreAsync(saved, codec).WaitAsync(_timeout);
        restored.Status.Should().Be(NavigationResult.Completed);
        next.Section.StackDepth.Should().Be(3);
        var ungroupedPage = next.Section.NavigationStack[1];

        // Act
        var result = await next.Session.Navigation.PushAsync(target, 42, options).WaitAsync(_timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        next.Section.CurrentPage.Should().BeSameAs(ungroupedPage);
        next.Section.StackDepth.Should().Be(2);
    }
}
