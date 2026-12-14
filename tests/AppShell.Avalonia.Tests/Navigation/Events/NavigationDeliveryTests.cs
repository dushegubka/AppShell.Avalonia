namespace AppShell.Avalonia.Tests.Navigation.Events;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Registration;
using Microsoft.Extensions.DependencyInjection;

public sealed class NavigationDeliveryTests
{
    [AvaloniaFact]
    public async Task PageScope_UsesEventsOfItsWindow()
    {
        // Arrange
        var services = new ServiceCollection().AddAppShellSession();
        services.AddScoped(static provider => new RegisteredPage(provider.GetRequiredService<INavigationEvents>()));
        await using var container = services.BuildServiceProvider(validateScopes: true);
        var factory = container.GetRequiredService<IServiceScopeFactory>();
        await using var a = new PageScopeNavigationFixture(pageScopeFactory: factory);
        await using var b = new PageScopeNavigationFixture(pageScopeFactory: factory);

        // Act
        await a.Session.Navigation.PushAsync<RegisteredPage>();
        await b.Session.Navigation.PushAsync<RegisteredPage>();

        // Assert
        a.Section.CurrentPage!.DataContext.Should().BeSameAs(a.Session.NavigationEvents);
        b.Section.CurrentPage!.DataContext.Should().BeSameAs(b.Session.NavigationEvents);
        a.Session.NavigationEvents.Should().NotBeSameAs(b.Session.NavigationEvents);
    }

    [AvaloniaFact]
    public async Task Observable_CompletesOnceWhenWindowCloses()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var observer = new PushObserver();
        using var sub = fixture.Session.NavigationEvents.Observe<PagePushed>().Subscribe(observer);

        // Act
        await fixture.Section.PushAsync(new ContentPage());
        fixture.Window.Close();
        await fixture.Session.DisposeAsync();

        // Assert
        observer.Count.Should().Be(1);
        observer.Completed.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Lifecycle_ResubscribesOnlyWhenEligibleAndStopsOnRemoval()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var received = new List<PagePushed>();
        life.Subscribe<PagePushed>(fixture.Session.NavigationEvents, received.Add, LifecyclePolicies.WhileActive);
        AppShell.SetLifecycle(fixture.Section, life);

        // Act
        await fixture.Section.PushAsync(new ContentPage());
        fixture.Shell.SelectedIndex = 1;
        await fixture.Section.PushAsync(new ContentPage());
        fixture.Shell.SelectedIndex = 0;
        await global::Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(static () => { },
            global::Avalonia.Threading.DispatcherPriority.Background);
        await fixture.Section.PushAsync(new ContentPage());
        AppShell.SetLifecycle(fixture.Section, null);
        await fixture.Section.PushAsync(new ContentPage());

        // Assert
        received.Should().HaveCount(2);
    }

    [AvaloniaFact]
    public async Task DisposalDuringCallback_PreventsFurtherDelivery()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var events = fixture.Session.NavigationEvents;
        var count = 0;
        var subscriptions = new List<IDisposable>();
        using var first = events.Subscribe<PagePushed>(_ => subscriptions.Single().Dispose());
        subscriptions.Add(events.Subscribe<PagePushed>(_ => count++));

        // Act
        await fixture.Section.PushAsync(new ContentPage());
        await fixture.Section.PushAsync(new ContentPage());

        // Assert
        count.Should().Be(0);
    }
}
