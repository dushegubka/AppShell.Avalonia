namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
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

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ForwardCommand_TracksParentBusyStateUntilRejectedBackCompletes(bool clearRoot)
    {
        await using var f = new RegionFixture();
        if (clearRoot)
        {
            AppShell.SetClearRootOnBack(f.Host, true);
        }
        else
        {
            await f.Reader.PushAsync(new ShellPageRequest("parent root")).WaitAsync(_timeout);
        }

        var child = new NavigationRegion { ForwardLimit = 1 };
        var host = new NavigationPage { Content = new ContentPage(), PageTransition = null };
        AppShell.SetRegion(host, child);
        var owner = new ContentPage { Content = new Grid { Children = { host } } };
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var permission = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        await f.Reader.PushAsync(new ShellPageContent(owner, CanLeaveAsync: token =>
        {
            entered.TrySetResult();
            return new ValueTask<bool>(permission.Task.WaitAsync(token));
        })).WaitAsync(_timeout);
        await child.PushAsync(AppShellPages.RegionMessage, 7).WaitAsync(_timeout);
        await child.GoBackAsync().WaitAsync(_timeout);

        var command = child.ForwardCommand;
        var availability = new List<bool>();
        command.CanExecuteChanged += (_, _) => availability.Add(command.CanExecute(null));
        command.CanExecute(null).Should().BeTrue();

        var closing = f.Reader.GoBackAsync();
        int notificationsBeforeDecision;
        try
        {
            await entered.Task.WaitAsync(_timeout);
            command.CanExecute(null).Should().BeFalse();
            availability.Should().NotBeEmpty();
            availability[^1].Should().BeFalse();
            (await child.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
            notificationsBeforeDecision = availability.Count;
        }
        finally
        {
            permission.TrySetResult(false);
            (await closing.WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
        }

        command.CanExecute(null).Should().BeTrue();
        availability.Skip(notificationsBeforeDecision).Should().Equal(true);
        child.CanGoForward.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task ForwardCommand_TracksOnlyTheOwningStackAndWindow()
    {
        await using var f = new RegionFixture();
        var reader = new NavigationRegion { ForwardLimit = 2 };
        var host = new NavigationPage { Content = new ContentPage(), PageTransition = null };
        f.Mount(reader, host);
        var shell = f.Window.Shell;
        var windowCommand = shell.ForwardCommand;
        var command = reader.ForwardCommand;
        var availability = new List<bool>();
        command.CanExecuteChanged += (_, _) => availability.Add(command.CanExecute(null));

        command.CanExecute(null).Should().BeFalse();
        await reader.PushAsync(AppShellPages.RegionMessage, 99).WaitAsync(_timeout);
        await reader.GoBackAsync().WaitAsync(_timeout);
        command.CanExecute(null).Should().BeTrue();
        windowCommand.CanExecute(null).Should().BeFalse();

        await host.PushModalAsync(new ContentPage(), null).WaitAsync(_timeout);
        command.CanExecute(null).Should().BeFalse();
        (await reader.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
        await host.PopModalAsync(null).WaitAsync(_timeout);
        command.CanExecute(null).Should().BeTrue();

        var replayed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        reader.Changed += (_, snapshot) =>
        {
            if (!snapshot.CanGoForward && host.StackDepth == 2)
            {
                replayed.TrySetResult();
            }
        };
        command.Execute(null);
        await replayed.Task.WaitAsync(_timeout);
        command.CanExecute(null).Should().BeFalse();
        host.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which.Number.Should().Be(99);

        await reader.GoBackAsync().WaitAsync(_timeout);
        await reader.PushAsync(AppShellPages.RegionMessage, 100).WaitAsync(_timeout);
        command.CanExecute(null).Should().BeFalse();
        await reader.GoBackAsync().WaitAsync(_timeout);
        await using var next = new AppShellSession();
        shell.Session = next;

        command.CanExecute(null).Should().BeFalse();
        shell.ForwardCommand.Should().BeSameAs(windowCommand);
        availability.Should().Contain(true).And.Contain(false);
    }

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
            var owner = f;
            Action move = () => owner.Mount(reader, next);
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
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Back_WhenPageOrViewModelUsedAsKey_DoesNotKeepItAlive(bool composite, bool useViewModel)
    {
        await VerifyKeyDoesNotRetainReferencesAsync(
            key => composite ? PageOptions.ReuseExisting((key, 1)) : PageOptions.ReuseExisting(key), useViewModel);
    }

    [AvaloniaFact]
    public async Task Back_WhenValueKeyReplacedWithPage_DoesNotKeepItAlive()
    {
        await VerifyKeyDoesNotRetainReferencesAsync(static page =>
        {
            var options = PageOptions.ReuseExisting((7, 42));
            var key = options.Key!.Value;
            return options with { Key = key with { Value = page } };
        }, useViewModel: false);
    }

    private static async Task VerifyKeyDoesNotRetainReferencesAsync(Func<object, PageOptions> createOptions,
        bool useViewModel)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        f.Section.ForwardLimit = 2;
        var probe = new CollectionProbe();

        // Act
        await PopWithKeyAsync(f, probe, createOptions, useViewModel).WaitAsync(_timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        f.Session.Navigation.CanGoForward.Should().BeTrue();
    }

    private static async Task PopWithKeyAsync(PageScopeNavigationFixture f, CollectionProbe probe,
        Func<object, PageOptions> createOptions, bool useViewModel)
    {
        var nav = f.Session.Navigation;
        await nav.PushAsync(AppShellPages.RegionMessage, 1);
        var page = f.Section.CurrentPage!;
        probe.Watch(page);
        var viewModel = page.DataContext!;
        probe.Watch(viewModel);
        await nav.PushAsync(AppShellPages.RegionMessage, 2, createOptions(useViewModel ? viewModel : page)).WaitAsync(_timeout);
        await nav.GoBackAsync().WaitAsync(_timeout);
        await nav.GoBackAsync().WaitAsync(_timeout);
        await f.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        f.Window.UpdateLayout();
    }
}
