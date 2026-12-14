namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Navigation.Guards;

public sealed class RegionConcurrencyTests
{
    [AvaloniaFact]
    public async Task Push_CreationOverlapsRemoval_RejectsLatePageBeforeItCanBypassChecks()
    {
        // Arrange
        await using var f = new RegionFixture();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var ready = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var draft = f.Reader.PushAsync(new ShellPageRequest(_ =>
        {
            entered.SetResult();
            return new ValueTask<ShellPageContent>(ready.Task);
        }));
        await entered.Task.WaitAsync(RegionFixture.Timeout);
        var gate = new TaskCompletionSource<PageLeaveRequest>(TaskCreationOptions.RunContinuationsAsynchronously);
        IDisposable? pending = null;
        AppShell.SetCanLeaveCommand(f.Window.Section.CurrentPage!, new SectionLeaveCommand(request =>
        {
            pending = request.GetDeferral();
            gate.SetResult(request);
        }));
        var replacing = f.Root.ReplaceStackAsync(new ShellPageRequest("next"));
        var decision = await gate.Task.WaitAsync(RegionFixture.Timeout);

        // Act
        ready.SetResult(new ShellPageContent("draft", CanLeaveAsync: _ => ValueTask.FromResult(false)));
        var result = await draft.WaitAsync(RegionFixture.Timeout);
        decision.Allow();
        pending?.Dispose();

        // Assert
        (await replacing.WaitAsync(RegionFixture.Timeout)).Should().Be(NavigationResult.Completed);
        result.Should().Be(NavigationResult.Rejected);
    }

    [AvaloniaFact]
    public async Task ClearRoot_WaitingForParentDecision_DoesNotAdmitUncheckedDraft()
    {
        // Arrange
        await using var f = new RegionFixture();
        AppShell.SetClearRootOnBack(f.Host, true);
        var child = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, child);
        var owner = new ContentPage { Content = new Grid { Children = { host } } };
        var gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await f.Reader.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent(owner, CanLeaveAsync: token =>
            {
                entered.SetResult();
                return new ValueTask<bool>(gate.Task.WaitAsync(token));
            })))).WaitAsync(RegionFixture.Timeout);
        await child.PushViewModelAsync("first").WaitAsync(RegionFixture.Timeout);
        var closing = f.Root.GoBackAsync();
        await entered.Task.WaitAsync(RegionFixture.Timeout);

        // Act
        var opened = await child.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
                new ShellPageContent("draft", CanLeaveAsync: _ => ValueTask.FromResult(false)))))
            .WaitAsync(RegionFixture.Timeout);
        gate.SetResult(true);

        // Assert
        (await closing.WaitAsync(RegionFixture.Timeout)).Should().Be(NavigationResult.Completed);
        opened.Should().Be(NavigationResult.Rejected);
        f.Host.StackDepth.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task Dispose_UnattachedRegion_ReleasesWaitingRequestWithoutRunningFactory()
    {
        // Arrange
        var region = new NavigationRegion();
        var pending = region.PushAsync(new ShellPageRequest(_ => throw new InvalidOperationException()));

        // Act
        await region.DisposeAsync();

        // Assert
        (await pending.WaitAsync(RegionFixture.Timeout)).Should().Be(NavigationResult.HostUnavailable);
        (await region.PushViewModelAsync("late").WaitAsync(RegionFixture.Timeout)).Should().Be(NavigationResult.HostUnavailable);
    }

    [AvaloniaFact]
    public async Task Back_ParentHasMultipleRegions_RestoresLastActiveChildWhenRevisited()
    {
        // Arrange
        await using var f = new RegionFixture();
        var firstSibling = new NavigationRegion();
        f.Mount(firstSibling, new NavigationPage { PageTransition = null });
        await f.Reader.PushViewModelAsync("one").WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushViewModelAsync("two");
        var nested = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, nested);
        var owner = new ContentPage { Content = new Grid { Children = { host } } };
        await f.Root.PushAsync(new ShellPageRequest(owner));
        await nested.PushViewModelAsync("three").WaitAsync(RegionFixture.Timeout);

        // Act
        var firstBack = await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);
        var secondBack = await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        firstBack.Should().Be(NavigationResult.Completed);
        secondBack.Should().Be(NavigationResult.Completed);
        f.Window.Section.StackDepth.Should().Be(1);
        f.Host.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Reattach_RemovalCallbackThrows_AlwaysReleasesRemovedScope()
    {
        // Arrange
        await using var f = new RegionFixture();
        var lifetime = new PageScopeNavigationTrackingLifetime();
        await f.Reader.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(
            new ShellPageContent("first", Lifetime: lifetime)))).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushViewModelAsync("second");
        var error = new FormatException();
        f.Host.PageRemoved += (_, _) => throw error;
        var errors = new List<Exception>();
        f.Reader.PageCleanupFailed += (_, exception) => errors.Add(exception);
        f.Layout.Children.Remove(f.Host);
        var next = new NavigationPage { PageTransition = null };

        // Act
        f.Mount(f.Reader, next);

        // Assert
        errors.Should().Contain(error);
        next.StackDepth.Should().Be(2);
        lifetime.Released.Should().BeFalse();
        (await f.Reader.ReplaceStackAsync(new ShellPageRequest("third")).WaitAsync(RegionFixture.Timeout))
            .Should().Be(NavigationResult.Completed);
        lifetime.Released.Should().BeTrue();
    }
}
