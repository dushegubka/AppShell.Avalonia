namespace AppShell.Avalonia.Tests.Navigation.SessionDisposal;

using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Registration;
using Support;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.Regions;

public sealed class SessionSwitchTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task Switch_AfterDisposingOldSession_DoesNotReviveDisposedPage()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        await using var next = new AppShellSession();
        var lifetime = new PageScopeNavigationTrackingLifetime();
        var page = new ContentPage();
        await f.Session.Navigation.PushAsync(new ShellPageContent(page, Lifetime: lifetime)).WaitAsync(_timeout);

        // Act
        await f.Session.DisposeAsync().AsTask().WaitAsync(_timeout);
        f.Shell.Session = next;

        // Assert
        lifetime.Released.Should().BeTrue();
        page.IsAttachedToVisualTree().Should().BeFalse();
        f.Section.NavigationStack.Should().NotContain(page);
    }

    [AvaloniaFact]
    public async Task Switch_WhileResolvingMapping_CannotBuildWithAnotherProvider()
    {
        // Arrange
        var built = false;
        await using var container = new ServiceCollection()
            .AddAppShellSession(pages => pages.Map<Version, ContentPage>(viewModel =>
            {
                built = true;
                return new ContentPage { DataContext = viewModel };
            })).BuildServiceProvider(validateScopes: true);
        await using var next = new AppShellSession();
        var provider = new SwitchingProvider(container);
        await using var f = new PageScopeNavigationFixture(pageServices: provider);
        var region = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, region);
        ((ContentPage)f.Section.CurrentPage!).Content = new Grid { Children = { host } };
        provider.Switch = () => f.Shell.Session = next;

        // Act
        var status = await region.PushViewModelAsync(new Version(1, 0)).WaitAsync(_timeout);

        // Assert
        status.Should().Be(NavigationResult.HostUnavailable);
        built.Should().BeFalse();
        host.StackDepth.Should().Be(0);
        region.Root.Should().BeSameAs(next.Navigation);
    }

    [AvaloniaFact]
    public async Task Switch_ThrowingRemoval_CompletesTransferAndReportsCleanup()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        await using var next = new AppShellSession();
        var lifetime = new PageScopeNavigationTrackingLifetime();
        var failure = new FormatException();
        Exception? observed = null;
        f.Session.PageCleanupFailed += (_, error) => observed = error;
        var page = new ContentPage();
        await f.Session.Navigation.PushAsync(new ShellPageContent(page, Lifetime: lifetime)).WaitAsync(_timeout);
        page.NavigatedFrom += (_, _) => throw failure;

        // Act
        f.Shell.Session = next;

        // Assert
        observed.Should().BeSameAs(failure);
        lifetime.Released.Should().BeTrue();
        (await next.Navigation.PushAsync(new ShellPageRequest("next")).WaitAsync(_timeout))
            .Should().Be(NavigationResult.Completed);
        (await f.Session.Navigation.PushAsync(new ShellPageRequest("stale")).WaitAsync(_timeout))
            .Should().Be(NavigationResult.HostUnavailable);
    }

    [AvaloniaFact]
    public async Task Switch_DuringNativeTransition_RejectsBeforeReleasingVisiblePage()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        await using var next = new AppShellSession();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var lifetime = new PageScopeNavigationTrackingLifetime();
        await f.Session.Navigation.PushAsync(new ShellPageContent("draft", Lifetime: lifetime,
            CanLeaveAsync: _ =>
            {
                entered.SetResult();
                return new ValueTask<bool>(decision.Task);
            })).WaitAsync(_timeout);
        var back = f.Session.Navigation.GoBackAsync();
        await entered.Task.WaitAsync(_timeout);

        // Act
        Action swap = () => f.Shell.Session = next;
        try
        {
            // Assert
            swap.Should().Throw<InvalidOperationException>();
            lifetime.Released.Should().BeFalse();
            f.Shell.Session.Should().BeSameAs(f.Session);
        }
        finally
        {
            decision.TrySetResult(false);
        }

        (await back.WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
        f.Shell.Session = next;
        f.Section.StackDepth.Should().Be(1);
        lifetime.Released.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Switch_RejectsLateAndQueuedWorkOfOriginalWindow()
    {
        // Arrange
        await using var f = new RegionFixture();
        await using var next = new AppShellSession();
        var entered = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var ready = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var lifetime = new PageScopeNavigationTrackingLifetime();
        var opening = f.Reader.PushAsync(new ShellPageRequest(token =>
        {
            entered.SetResult(token);
            return new ValueTask<ShellPageContent>(ready.Task);
        }));
        var token = await entered.Task.WaitAsync(_timeout);
        var queued = f.Reader.PushAsync(new ShellPageRequest("old request"));

        // Act
        f.Window.Shell.Session = next;
        ready.TrySetResult(new ShellPageContent("old account", Lifetime: lifetime));

        // Assert
        (await opening.WaitAsync(_timeout)).Should().Be(NavigationResult.HostUnavailable);
        (await queued.WaitAsync(_timeout)).Should().Be(NavigationResult.HostUnavailable);
        token.IsCancellationRequested.Should().BeTrue();
        await f.Reader.WhenPagesReleasedAsync().WaitAsync(_timeout);
        lifetime.Released.Should().BeTrue();
        f.Host.StackDepth.Should().Be(0);
        (await f.Reader.PushAsync(new ShellPageRequest("new")).WaitAsync(_timeout)).Should()
            .Be(NavigationResult.Completed);
    }

    [AvaloniaFact]
    public async Task Switch_RemovesOwnedPageBeforeReleasingItsScope()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        await using var next = new AppShellSession();
        var page = new ContentPage();
        var resource = new PageScopeNavigationTrackingLifetime();
        await f.Session.Navigation.PushAsync(new ShellPageContent(page, Lifetime: resource)).WaitAsync(_timeout);

        // Act
        f.Shell.Session = next;
        await f.Session.DisposeAsync().AsTask().WaitAsync(_timeout);

        // Assert
        f.Section.NavigationStack.Should().NotContain(page);
        page.IsAttachedToVisualTree().Should().BeFalse();
        resource.Released.Should().BeTrue();
        next.Navigation.CanGoBack.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Switch_DeclarativeRegion_TransfersBackAndSurvivesOldOwner()
    {
        // Arrange
        await using var f = new RegionFixture();
        await using var next = new AppShellSession();
        await f.Reader.PushAsync(new ShellPageRequest("message")).WaitAsync(_timeout);
        await f.Reader.PushAsync(new ShellPageRequest("attachment")).WaitAsync(_timeout);

        // Act
        f.Window.Shell.Session = next;
        await f.Window.Session.DisposeAsync().AsTask().WaitAsync(_timeout);

        // Assert
        f.Reader.Root.Should().BeSameAs(next.Navigation);
        (await next.Navigation.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        f.Host.StackDepth.Should().Be(1);
        (await f.Reader.PushAsync(new ShellPageRequest("another")).WaitAsync(_timeout))
            .Should().Be(NavigationResult.Completed);
    }
}
