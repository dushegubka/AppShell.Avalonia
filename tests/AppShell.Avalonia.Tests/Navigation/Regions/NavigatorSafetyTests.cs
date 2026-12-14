namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Registration;
using Microsoft.Extensions.DependencyInjection;

public sealed class NavigatorSafetyTests
{
    [AvaloniaFact]
    public async Task Guards_TwoBusyRegions_DoNotWaitOnEachOther()
    {
        // Arrange
        await using var f = new RegionFixture();
        var first = f.Reader;
        var second = new NavigationRegion();
        f.Mount(second, new NavigationPage { PageTransition = null });
        using var limit = new CancellationTokenSource(RegionFixture.Timeout);
        var token = limit.Token;
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var both = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var results = new List<NavigationResult>();
        var entered = 0;

        async ValueTask<bool> Guard(INavigator other)
        {
            if (++entered == 2)
            {
                ready.TrySetResult();
            }

            await ready.Task.WaitAsync(token);
            results.Add(await other.PushAsync(new ShellPageRequest("nested"), token));
            if (results.Count == 2)
            {
                both.TrySetResult();
            }

            await both.Task.WaitAsync(token);
            return false;
        }

        await first.PushAsync(new ShellPageRequest("one"), token);
        await second.PushAsync(new ShellPageRequest("two"), token);
        await first.PushAsync(new ShellPageContent("draft one", CanLeaveAsync: _ => Guard(second)), token);
        await second.PushAsync(new ShellPageContent("draft two", CanLeaveAsync: _ => Guard(first)), token);

        // Act
        var attempts = await Task.WhenAll(first.GoBackAsync(token), second.GoBackAsync(token)).WaitAsync(token);

        // Assert
        attempts.Should().Equal(NavigationResult.Rejected, NavigationResult.Rejected);
        results.Should().Equal(NavigationResult.Rejected, NavigationResult.Rejected);
        first.Current.CurrentContent.Should().Be("draft one");
        second.Current.CurrentContent.Should().Be("draft two");
    }

    [AvaloniaFact]
    public async Task Join_QueuedBehindGuard_CannotBeJoinedFromThatGuard()
    {
        // Arrange
        await using var f = new RegionFixture();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var proceed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var limit = new CancellationTokenSource(RegionFixture.Timeout);
        var token = limit.Token;
        var request = new ShellPageRequest("next") { Options = PageOptions.JoinDuplicates(2) };
        var nav = f.Reader;
        await nav.PushAsync(new ShellPageRequest("root"), token);
        var inner = NavigationResult.Completed;
        await nav.PushAsync(new ShellPageContent("draft", CanLeaveAsync: async _ =>
        {
            entered.SetResult();
            await proceed.Task.WaitAsync(token);
            inner = await nav.PushAsync(request, token);
            return true;
        }), token);
        var back = nav.GoBackAsync(token);
        await entered.Task.WaitAsync(token);

        // Act
        var queued = nav.PushAsync(request, token);
        proceed.SetResult();
        var results = await Task.WhenAll(back, queued).WaitAsync(token);

        // Assert
        inner.Should().Be(NavigationResult.Rejected);
        results.Should().Equal(NavigationResult.Completed, NavigationResult.Completed);
        nav.Current.CurrentContent.Should().Be("next");
        f.Host.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task NativeGuard_AwaitsSameNavigator_RejectsReentry()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        using var limit = new CancellationTokenSource(RegionFixture.Timeout);
        var token = limit.Token;
        var navigator = f.Session.Navigation;
        var page = new ContentPage();
        var nested = NavigationResult.Completed;
        page.Navigating += async _ =>
        {
            await Task.Yield();
            nested = await navigator.PushAsync(new ShellPageRequest("nested"), token);
        };
        await navigator.PushAsync(new ShellPageRequest(page), token);

        // Act
        var result = await navigator.GoBackAsync(token).WaitAsync(token);

        // Assert
        nested.Should().Be(NavigationResult.Rejected);
        result.Should().Be(NavigationResult.Completed);
        f.Section.StackDepth.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Push_ContentWithGuard_TracksLifetimeAndChecksLeave(bool direct)
    {
        // Arrange
        await using var f = new RegionFixture();
        await f.Reader.PushAsync(new ShellPageRequest("root")).WaitAsync(RegionFixture.Timeout);
        var lifetime = new PageScopeNavigationTrackingLifetime();
        var checks = 0;
        var page = new ShellPageContent("draft", Lifetime: lifetime,
            CanLeaveAsync: _ => ValueTask.FromResult(++checks > 1));

        // Act
        var opened = direct ? await f.Reader.PushAsync(page) : await f.Reader.PushAsync(new ShellPageRequest(page));
        var back = await f.Reader.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        opened.Should().Be(NavigationResult.Completed);
        back.Should().Be(NavigationResult.Rejected);
        f.Reader.Current.CurrentContent.Should().Be("draft");
        checks.Should().Be(1);
        lifetime.Released.Should().BeFalse();
        (await f.Reader.GoBackAsync()).Should().Be(NavigationResult.Completed);
        lifetime.Released.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task SelectSection_FromRegion_UsesWindowGuardAndDoesNotMutateOnDenial()
    {
        // Arrange
        await using var f = new RegionFixture();
        var nested = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, nested);
        var owner = new ContentPage { Content = new Grid { Children = { host } } };
        var calls = 0;
        await f.Root.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(owner,
            CanLeaveAsync: _ => ValueTask.FromResult(++calls > 1))))).WaitAsync(RegionFixture.Timeout);

        // Act
        var status = await nested.SelectSectionAsync(new ShellSectionId("other"))
            .WaitAsync(RegionFixture.Timeout);

        // Assert
        status.Should().Be(NavigationResult.Rejected);
        calls.Should().Be(1);
        f.Window.Shell.SelectedSection.Should().BeSameAs(f.Window.Section);
        (await nested.SelectSectionAsync(new ShellSectionId("other")))
            .Should().Be(NavigationResult.Completed);
        f.Window.Shell.SelectedSection.Should().BeSameAs(f.Window.OtherSection);
    }

    [AvaloniaFact]
    public async Task Push_InsideGuard_ReturnsRejectedWithoutBlockingBack()
    {
        // Arrange
        await using var f = new RegionFixture();
        var reader = f.Reader;
        await reader.PushAsync(new ShellPageRequest("root")).WaitAsync(RegionFixture.Timeout);
        using var limit = new CancellationTokenSource(RegionFixture.Timeout);
        var cancellation = limit.Token;
        var inner = NavigationResult.Completed;
        await reader.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent("draft",
            CanLeaveAsync: async _ =>
            {
                await Task.Yield();
                inner = await reader.PushAsync(new ShellPageRequest("nested"), cancellation);
                return true;
            }))));

        // Act
        var outer = await reader.GoBackAsync(limit.Token).WaitAsync(RegionFixture.Timeout);

        // Assert
        inner.Should().Be(NavigationResult.Rejected);
        outer.Should().Be(NavigationResult.Completed);
        reader.Current.CurrentContent.Should().Be("root");
    }

    [AvaloniaFact]
    public async Task Root_BeforeAttachment_NeverTargetsTheLocalStack()
    {
        // Arrange
        var region = new NavigationRegion();
        await using var lifetime = region;

        // Act
        Action get = () => _ = region.Root;

        // Assert
        get.Should().Throw<InvalidOperationException>();
    }

    [AvaloniaFact]
    public async Task Push_ExplicitFactoryWithUnrelatedContainer_StillWorks()
    {
        // Arrange
        await using var services =
            new ServiceCollection().AddAppShellSession().BuildServiceProvider(validateScopes: true);
        await using var f =
            new PageScopeNavigationFixture(services, services.GetRequiredService<IServiceScopeFactory>());
        var reader = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, reader);
        ((ContentPage)f.Section.CurrentPage!).Content = new Grid { Children = { host } };
        var target = ShellPageTarget<int>.Create<string>((_, input) => input.Input.ToString(),
            model => new ContentPage { Content = model });

        // Act
        var result = await reader.PushAsync(target, 43).WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        reader.Current.CurrentContent.Should().Be("43");
    }
}
