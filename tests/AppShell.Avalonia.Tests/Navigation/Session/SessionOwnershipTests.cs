namespace AppShell.Avalonia.Tests.Navigation.Session;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Groups;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.Regions;
using global::AppShell.Avalonia.Tests.Navigation.SessionDisposal.Support;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;
using Microsoft.Extensions.DependencyInjection;

public sealed class SessionOwnershipTests
{
    private static readonly TimeSpan _timeout = PageScopeNavigationFixture.Timeout;

    [AvaloniaFact]
    public async Task FailedPageFactory_DrainsPageDependenciesBeforeTheGroup()
    {
        // Arrange
        var draft = new SharedDraft();
        var pending = new PendingRelease();
        await using var container = new ServiceCollection().AddAppShellSession()
            .AddAppShellGroupState<SharedDraft>(_ => draft)
            .AddScoped(_ => pending)
            .AddScoped<RegisteredPage>(provider =>
            {
                _ = provider.GetRequiredService<ShellGroupState<SharedDraft>>();
                _ = provider.GetRequiredService<PendingRelease>();
                throw new FormatException();
            }).BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);

        // Act
        Func<Task> open = () => window.Navigation.PushAsync<RegisteredPage>(
            new PageOptions { Group = new ShellPageGroup() }).WaitAsync(_timeout);
        try
        {
            await open.Should().ThrowAsync<FormatException>();
            await pending.Started.Task.WaitAsync(_timeout);

            // Assert
            draft.DisposeCount.Should().Be(0);
        }
        finally
        {
            pending.Finish.TrySetResult();
        }

        await window.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        draft.DisposeCount.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task CustomSessionFactory_AppliesOnlyAtWindowRoot()
    {
        // Arrange
        var created = 0;
        await using var container = new ServiceCollection()
            .AddScoped(provider =>
            {
                created++;
                return new AppShellSession
                {
                    PageScopeFactory = provider.GetRequiredService<IServiceScopeFactory>(),
                    DefaultToastDuration = TimeSpan.FromSeconds(15)
                };
            })
            .AddAppShell(shell => shell.MaxPendingNavigations = 12)
            .AddScoped<InjectionPage>().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);

        // Act
        await window.Navigation.PushAsync<InjectionPage>().WaitAsync(_timeout);
        var page = window.Section.CurrentPage.Should().BeOfType<InjectionPage>().Which;

        // Assert
        created.Should().Be(1);
        page.Session.MaxPendingNavigations.Should().Be(12);
        page.Session.Navigation.Should().BeSameAs(page.NavigationService);
        page.Session.DefaultToastDuration.Should().Be(TimeSpan.FromSeconds(15));
        await window.Navigation.GoBackAsync().WaitAsync(_timeout);
        await window.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        (await window.Navigation.PushAsync(new ShellPageRequest("next")).WaitAsync(_timeout))
            .Should().Be(NavigationResult.Completed);
    }

    [AvaloniaFact]
    public async Task PageScope_UsesItsWindowAndDoesNotOwnIt()
    {
        // Arrange
        await using var container = new ServiceCollection().AddAppShell().AddScoped<InjectionPage>()
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        await using var other = new ShellWindow(container);
        await window.Navigation.PushAsync<InjectionPage>().WaitAsync(_timeout);
        var page = window.Section.CurrentPage.Should().BeOfType<InjectionPage>().Which;

        // Act
        var opened = await page.Session.Navigation.PushAsync(new ShellPageRequest("detail")).WaitAsync(_timeout);

        // Assert
        opened.Should().Be(NavigationResult.Completed);
        page.Session.Navigation.Should().BeSameAs(page.NavigationService);
        window.Section.StackDepth.Should().Be(3);
        other.Section.StackDepth.Should().Be(1);
        await window.Navigation.GoBackAsync().WaitAsync(_timeout);
        await window.Navigation.GoBackAsync().WaitAsync(_timeout);
        await window.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        var next = await window.Navigation.PushAsync(new ShellPageRequest("again")).WaitAsync(_timeout);
        next.Should().Be(NavigationResult.Completed);
    }

    [AvaloniaFact]
    public async Task RegionScope_SessionBelongsToWindowAndNavigatorStaysLocal()
    {
        // Arrange
        await using var container = new ServiceCollection().AddAppShell().AddScoped<InjectionPage>()
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        var region = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, region);
        ((ContentPage)window.Section.CurrentPage!).Content = new Grid { Children = { host } };

        // Act
        await region.PushAsync<InjectionPage>().WaitAsync(_timeout);
        var page = host.CurrentPage.Should().BeOfType<InjectionPage>().Which;

        // Assert
        page.NavigationService.Should().BeSameAs(region);
        page.Session.Navigation.Should().BeSameAs(window.Navigation);
        page.Session.NavigationEvents.Should().BeSameAs(window.Session.NavigationEvents);
        await page.Session.DisposeAsync();
        var next = await region.PushAsync(new ShellPageRequest("inside")).WaitAsync(_timeout);
        next.Should().Be(NavigationResult.Completed);
        host.StackDepth.Should().Be(2);
        window.Section.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task GroupScope_DisposalDoesNotCloseWindow()
    {
        // Arrange
        var services = new ServiceCollection().AddAppShellSession()
            .AddAppShellGroupState<AppShellSession>(static provider => provider.GetRequiredService<AppShellSession>())
            .AddScoped(static provider => new RegisteredPage(
                provider.GetRequiredService<ShellGroupState<AppShellSession>>().Value));
        await using var container = services.BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        var options = new PageOptions { Group = new ShellPageGroup() };

        // Act
        await window.Navigation.PushAsync<RegisteredPage>(options).WaitAsync(_timeout);
        var session = window.Section.CurrentPage!.DataContext.Should().BeOfType<AppShellSession>().Which;
        await window.Navigation.GoBackAsync().WaitAsync(_timeout);
        await window.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);

        // Assert
        session.Navigation.Should().BeSameAs(window.Navigation);
        var next = await window.Navigation.PushAsync(new ShellPageRequest("again")).WaitAsync(_timeout);
        next.Should().Be(NavigationResult.Completed);
    }

    [AvaloniaFact]
    public async Task PageScope_Dispose_DetachesCleanupListenerFromLiveWindow()
    {
        // Arrange
        var probe = new CollectionProbe();
        await using var container = new ServiceCollection().AddAppShell()
            .AddScoped(provider =>
            {
                var captured = new object();
                probe.Watch(captured);
                var session = provider.GetRequiredService<AppShellSession>();
                session.PageCleanupFailed += (_, _) => GC.KeepAlive(captured);
                return new RegisteredPage("detail");
            }).BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        await window.Navigation.PushAsync<RegisteredPage>().WaitAsync(_timeout);

        // Act
        await window.Navigation.GoBackAsync().WaitAsync(_timeout);
        await window.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);

        // Assert
        await probe.VerifyReleasedAsync().WaitAsync(TimeSpan.FromSeconds(15));
        window.Section.StackDepth.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task RegionScope_DeferredResolutionAfterRemoval_RemembersWindowUntilReleased()
    {
        // Arrange
        await using var container = new ServiceCollection().AddAppShell()
            .AddScoped(provider =>
                new RegisteredPage(new Lazy<AppShellSession>(() => provider.GetRequiredService<AppShellSession>())))
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        var hold = new PendingRelease();
        try
        {
            await window.Navigation.PushAsync(new ShellPageRequest(new ShellPageContent("pending", Lifetime: hold)))
                .WaitAsync(_timeout);
            await window.Navigation.GoBackAsync().WaitAsync(_timeout);
            await hold.Started.Task.WaitAsync(_timeout);
            var region = new NavigationRegion();
            var host = new NavigationPage { PageTransition = null };
            AppShell.SetRegion(host, region);
            var body = new Grid { Children = { host } };
            await window.Navigation.PushAsync(new ShellPageRequest(body)).WaitAsync(_timeout);
            await region.PushAsync<RegisteredPage>().WaitAsync(_timeout);
            var lazy = host.CurrentPage!.DataContext.Should().BeOfType<Lazy<AppShellSession>>().Which;

            // Act
            await window.Navigation.GoBackAsync().WaitAsync(_timeout);

            // Assert
            region.Parent.Should().BeNull();
            lazy.IsValueCreated.Should().BeFalse();
            lazy.Value.Navigation.Should().BeSameAs(window.Navigation);
        }
        finally
        {
            hold.Finish.TrySetResult();
            await window.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        }
    }

    [AvaloniaFact]
    public async Task PageScope_ConcurrentSubscriptions_EachObserverReceivesOneNotification()
    {
        // Arrange
        const int Listeners = 32;
        await using var container = new ServiceCollection().AddAppShell().AddScoped<InjectionPage>()
            .BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        await window.Navigation.PushAsync<InjectionPage>().WaitAsync(_timeout);
        var page = window.Section.CurrentPage.Should().BeOfType<InjectionPage>().Which;
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new int[Listeners];
        var subscriptions = Enumerable.Range(0, Listeners).Select(index => start.Task.ContinueWith(
            _ => page.Session.PageCleanupFailed += (_, _) => Interlocked.Increment(ref calls[index]),
            CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default)).ToArray();
        var resource = new PendingRelease();
        await window.Navigation.PushAsync(new ShellPageContent("temporary", Lifetime: resource)).WaitAsync(_timeout);

        // Act
        start.SetResult();
        try
        {
            await Task.WhenAll(subscriptions).WaitAsync(_timeout);
            await window.Navigation.GoBackAsync().WaitAsync(_timeout);
        }
        finally
        {
            resource.Finish.TrySetException(new FormatException());
        }

        await window.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);

        // Assert
        calls.Should().OnlyContain(count => count == 1);
    }
}
