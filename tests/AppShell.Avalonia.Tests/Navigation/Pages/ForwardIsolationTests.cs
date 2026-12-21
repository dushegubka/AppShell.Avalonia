namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.Regions;

public sealed class ForwardIsolationTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(6);

    [AvaloniaFact]
    public async Task RejectedTransferDuringForward_DoesNotReplayCommittedStepTwice()
    {
        // Arrange
        await using var f = new RegionFixture();
        var reader = new NavigationRegion { ForwardLimit = 2 };
        var original = new NavigationPage { Content = new ContentPage(), PageTransition = null };
        f.Mount(reader, original);
        await reader.PushAsync(AppShellPages.RegionMessage, 42).WaitAsync(_timeout);
        await reader.GoBackAsync().WaitAsync(_timeout);
        var transition = new PageScopeNavigationPausedTransition();
        original.PageTransition = transition;
        var pending = reader.GoForwardAsync();
        var next = new NavigationPage { PageTransition = null };
        try
        {
            await transition.Started.WaitAsync(_timeout);
            original.StackDepth.Should().Be(2);

            // Act
            f.Layout.Children.Remove(original);
            Action move = () => f.Mount(reader, next);
            move.Should().Throw<InvalidOperationException>();
        }
        finally
        {
            transition.Finish();
        }

        await pending.WaitAsync(_timeout);
        f.Layout.Children.Remove(next);
        f.Layout.Children.Add(original);

        // Assert
        original.StackDepth.Should().Be(2);
        reader.CanGoForward.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Reattach_MovesBothStacksToReplacementHostInSameWindow()
    {
        // Arrange
        await using var f = new RegionFixture();
        var reader = new NavigationRegion { ForwardLimit = 3 };
        var first = new NavigationPage { Content = new ContentPage(), PageTransition = null };
        f.Mount(reader, first);
        await reader.PushAsync(AppShellPages.RegionMessage, 1).WaitAsync(_timeout);
        await reader.PushAsync(AppShellPages.RegionMessage, 2).WaitAsync(_timeout);
        await reader.GoBackAsync().WaitAsync(_timeout);
        var previous = first.CurrentPage;

        // Act
        f.Layout.Children.Remove(first);
        var next = new NavigationPage { PageTransition = null };
        f.Mount(reader, next);

        // Assert
        next.CurrentPage.Should().BeSameAs(previous);
        (await reader.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        next.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which.Number.Should().Be(2);
        next.StackDepth.Should().Be(3);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InactiveSection_EditOrDisable_DiscardsOldHistory(bool edit)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        f.Section.ForwardLimit = 3;
        var nav = f.Session.Navigation;
        await nav.PushAsync(AppShellPages.RegionMessage, 22).WaitAsync(_timeout);
        await nav.GoBackAsync().WaitAsync(_timeout);
        await nav.SelectSectionAsync(new ShellSectionId("other")).WaitAsync(_timeout);

        // Act
        if (edit)
        {
            await f.Section.PushAsync(new ContentPage(), null).WaitAsync(_timeout);
        }
        else
        {
            f.Section.ForwardLimit = 0;
            f.Section.ForwardLimit = 3;
        }

        await nav.SelectSectionAsync(new ShellSectionId("main")).WaitAsync(_timeout);

        // Assert
        nav.CanGoForward.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task SwitchingWindowSession_RegionDoesNotCarryHistoryAcrossOwners()
    {
        // Arrange
        await using var f = new RegionFixture();
        var reader = new NavigationRegion { ForwardLimit = 2 };
        f.Mount(reader, new NavigationPage { Content = new ContentPage(), PageTransition = null });
        await reader.PushAsync(AppShellPages.RegionMessage, 99).WaitAsync(_timeout);
        await reader.GoBackAsync().WaitAsync(_timeout);
        reader.CanGoForward.Should().BeTrue();
        await using var next = new AppShellSession();

        // Act
        f.Window.Shell.Session = next;

        // Assert
        reader.CanGoForward.Should().BeFalse();
        (await reader.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.NoHistory);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Back_WhenPageUsedAsKey_DoesNotKeepItAlive(bool composite)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        f.Section.ForwardLimit = 2;
        var probe = new CollectionProbe();

        // Act
        await PopWithKeyAsync(f, probe, composite).WaitAsync(_timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        f.Session.Navigation.CanGoForward.Should().BeTrue();
    }

    private static async Task PopWithKeyAsync(PageScopeNavigationFixture f, CollectionProbe probe, bool composite)
    {
        var nav = f.Session.Navigation;
        await nav.PushAsync(AppShellPages.RegionMessage, 1);
        var page = f.Section.CurrentPage!;
        probe.Watch(page);
        probe.Watch(page.DataContext!);
        await nav.PushAsync(AppShellPages.RegionMessage, 2, PageOptions.ReuseExisting(composite ? (page, 1) : page));
        await nav.GoBackAsync();
        await nav.GoBackAsync();
        await f.Session.WhenPagesReleasedAsync();
        f.Window.UpdateLayout();
    }
}
