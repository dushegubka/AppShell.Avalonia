namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;
using Microsoft.Extensions.DependencyInjection;

public sealed class RegionBoundaryTests
{
    [AvaloniaFact]
    public async Task ClearRoot_BehaviorChangesDuringGuard_RechecksBeforeRemoving()
    {
        // Arrange
        await using var f = new RegionFixture();
        var page = new ContentPage();
        var host = f.Host;
        AppShell.SetClearRootOnBack(host, true);
        AppShell.SetCanLeaveCommand(page, new SectionLeaveCommand(request =>
        {
            AppShell.SetClearRootOnBack(host, false);
            request.Allow();
        }));
        await f.Reader.PushAsync(new ShellPageRequest(page)).WaitAsync(RegionFixture.Timeout);

        // Act
        var result = await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        host.CurrentPage.Should().BeSameAs(page);
        f.Root.CanGoBack.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ParentPop_ChildDenies_DoesNotAskParentOrDiscardEitherPage()
    {
        // Arrange
        await using var f = new RegionFixture();
        var nested = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, nested);
        var parent = new ContentPage { Content = new Grid { Children = { host } } };
        var calls = 0;
        AppShell.SetCanLeaveCommand(parent, new SectionLeaveCommand(request =>
        {
            calls++;
            request.Allow();
        }));
        await f.Root.PushAsync(new ShellPageRequest(parent)).WaitAsync(RegionFixture.Timeout);
        var child = new ContentPage();
        AppShell.SetCanLeaveCommand(child, new SectionLeaveCommand(request => request.Deny()));
        await nested.PushAsync(new ShellPageRequest(child)).WaitAsync(RegionFixture.Timeout);

        // Act
        var result = await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        calls.Should().Be(0);
        f.Window.Section.CurrentPage.Should().BeSameAs(parent);
        host.CurrentPage.Should().BeSameAs(child);
    }

    [AvaloniaFact]
    public async Task NativeBack_ParentToolbar_PopsChildFirst()
    {
        // Arrange
        await using var f = new RegionFixture();
        var region = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, region);
        var parent = new ContentPage { Content = new Grid { Children = { host } } };
        await f.Root.PushAsync(new ShellPageRequest(parent)).WaitAsync(RegionFixture.Timeout);
        await region.PushViewModelAsync("first").WaitAsync(RegionFixture.Timeout);
        await region.PushViewModelAsync("second");

        // Act
        var popped = await f.Window.Section.PopAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        popped.Should().BeNull();
        host.StackDepth.Should().Be(1);
        f.Window.Section.CurrentPage.Should().BeSameAs(parent);
    }

    [AvaloniaFact]
    public async Task Lifecycle_Debounce_UsesWindowTime()
    {
        // Arrange
        var clock = new ManualClock();
        await using var owner = new PageScopeNavigationFixture(timeProvider: clock);
        var region = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, region);
        ((ContentPage)owner.Section.CurrentPage!).Content = new Grid { Children = { host } };
        var page = new ContentPage();
        var life = new ShellLifecycle();
        var calls = 0;
        var operation = LifecycleOperation.WhileActive(_ =>
        {
            calls++;
            return Task.CompletedTask;
        }).Debounce(TimeSpan.FromMinutes(1));
        life.Add(operation);
        AppShell.SetLifecycle(page, life);

        // Act
        await region.PushAsync(new ShellPageRequest(page)).WaitAsync(RegionFixture.Timeout);

        // Assert
        calls.Should().Be(0);
        var timer = clock.Timers.Should().ContainSingle(item => !item.IsDisposed).Which;
        timer.InvokeCallback();
        await operation.WaitAsync().WaitAsync(RegionFixture.Timeout);
        calls.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task GeneratedPage_ScopeFactoryOnly_StillResolvesRegisteredDependencies()
    {
        // Arrange
        await using var services =
            new ServiceCollection().AddAppShell().BuildServiceProvider(validateScopes: true);
        await using var f =
            new PageScopeNavigationFixture(pageScopeFactory: services.GetRequiredService<IServiceScopeFactory>());
        var region = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, region);
        ((ContentPage)f.Section.CurrentPage!).Content = new Grid { Children = { host } };

        // Act
        var result = await region.PushAsync(AppShellPages.FlightStatus, 60).WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        host.CurrentPage!.DataContext.Should().BeOfType<FlightStatusViewModel>().Which.FlightNumber.Should().Be(60);
    }

    [AvaloniaFact]
    public async Task History_ControlOnlyPages_OmitsMissingViewModelsWithoutLeavingStaleColumns()
    {
        // Arrange
        await using var f = new RegionFixture();
        var history = new ItemsControl();
        RegionHistory.SetSource(history, f.Reader);
        RegionHistory.SetMinPaneWidth(history, 100);
        f.Layout.Children.Insert(0, history);
        await f.Reader.PushViewModelAsync("old").WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest(new ContentPage { Content = new Border() }));
        f.Layout.Arrange(new global::Avalonia.Rect(0, 0, 240, 300));
        history.ItemsView.Count.Should().Be(1);

        // Act
        await f.Reader.PushViewModelAsync("next").WaitAsync(RegionFixture.Timeout);

        // Assert
        history.ItemsView.Count.Should().Be(0);
        f.Host.StackDepth.Should().Be(3);
    }
}
