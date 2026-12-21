namespace AppShell.Avalonia.Tests.Navigation.State;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.Regions;

public sealed class SectionStateTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(6);

    [AvaloniaFact]
    public async Task Capture_PrivateDynamicRoot_DoesNotSaveChildren()
    {
        // Arrange
        await using var first = new PageScopeNavigationFixture();
        var nav = first.Session.Navigation;
        await nav.ReplaceStackAsync(new ShellPageRequest("private")).WaitAsync(_timeout);
        await nav.PushAsync(AppShellPages.RegionMessage, 47).WaitAsync(_timeout);

        // Act
        var state = await first.Session.CaptureAsync(new IdentityCodec()).WaitAsync(_timeout);

        // Assert
        state.Sections["main"].Should().BeEmpty();
    }

    [AvaloniaTheory]
    [InlineData("main")]
    [InlineData(null)]
    [InlineData(" ")]
    public async Task Restore_InactiveHistory_PreservesInitialSelectionWhenActiveHasNoId(string? id)
    {
        // Arrange
        var codec = new IdentityCodec();
        await using var first = new PageScopeNavigationFixture();
        first.OtherSection.PageTransition = null;
        var other = new ShellSectionId("other");
        var nav = first.Session.Navigation;
        await nav.SelectSectionAsync(other).WaitAsync(_timeout);
        await nav.PushAsync(AppShellPages.RegionMessage, 47).WaitAsync(_timeout);
        await nav.SelectSectionAsync(new ShellSectionId("main")).WaitAsync(_timeout);
        first.Section.Id = id;
        var saved = await first.Session.CaptureAsync(codec).WaitAsync(_timeout);
        await using var next = new PageScopeNavigationFixture();
        next.Section.Id = id;
        next.OtherSection.PageTransition = null;
        next.Session.RegisterRestorablePages();

        // Act
        var result = await next.Session.RestoreAsync(saved, codec).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.Completed);
        next.Shell.SelectedSection.Should().BeSameAs(next.Section);
        next.OtherSection.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>()
            .Which.Number.Should().Be(47);
        next.OtherSection.StackDepth.Should().Be(2);
    }
}
