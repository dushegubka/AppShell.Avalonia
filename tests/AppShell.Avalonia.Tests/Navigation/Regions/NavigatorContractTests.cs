namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Navigation.Session;
using Microsoft.Extensions.DependencyInjection;

public sealed class NavigatorContractTests
{
    [AvaloniaFact]
    public async Task DeepLink_OverlappingOpens_ResolvesOneOwner()
    {
        // Arrange
        await using var f = new RegionFixture();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var proceed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var created = 0;
        var links = new ShellDeepLinks().MapRegion("mail://inbox/{id}", AppShellPages.RegionMessage, f.Root, () =>
        {
            created++;
            var region = new NavigationRegion();
            var host = new NavigationPage { PageTransition = null };
            AppShell.SetRegion(host, region);
            return (region, new ShellPageRequest(async token =>
            {
                entered.TrySetResult();
                await proceed.Task.WaitAsync(token);
                return new ShellPageContent(new Grid { Children = { host } });
            }));
        });

        // Act
        var first = links.OpenAsync(new Uri("mail://inbox/1"));
        await entered.Task.WaitAsync(RegionFixture.Timeout);
        var second = links.OpenAsync(new Uri("mail://inbox/2"));
        proceed.SetResult();
        var results = await Task.WhenAll(first, second).WaitAsync(RegionFixture.Timeout);

        // Assert
        results.Should().OnlyContain(x => x == NavigationResult.Completed);
        created.Should().Be(1);
        f.Window.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task AddAppShell_ResolvesOneNavigatorAndLocalServicesPerWindow()
    {
        // Arrange
        await using var container = new ServiceCollection().AddAppShell().BuildServiceProvider(validateScopes: true);
        await using var scope = container.CreateAsyncScope();
        await using var second = container.CreateAsyncScope();

        // Act
        var root = scope.ServiceProvider.GetRequiredService<AppShellSession>();
        var navigation = scope.ServiceProvider.GetRequiredService<INavigator>();

        // Assert
        navigation.Should().BeSameAs(root.Navigation);
        scope.ServiceProvider.GetRequiredService<IBackNavigator>().Should().BeSameAs(navigation);
        scope.ServiceProvider.GetRequiredService<IPageNavigator>().Should().BeSameAs(navigation);
        scope.ServiceProvider.GetRequiredService<IPageResultNavigator>().Should().BeSameAs(navigation);
        var overlays = scope.ServiceProvider.GetRequiredService<IOverlayServices>();
        overlays.Dialogs.Should().BeSameAs(navigation.Dialogs);
        overlays.BottomSheets.Should().BeSameAs(navigation.BottomSheets);
        overlays.Modals.Should().BeSameAs(navigation.Modals);
        overlays.Popups.Should().BeSameAs(navigation.Popups);
        overlays.Toasts.Should().BeSameAs(navigation.Toasts);
        overlays.Should().NotBeSameAs(second.ServiceProvider.GetRequiredService<IOverlayServices>());
        navigation.Root.Should().BeSameAs(navigation);
        navigation.Should().NotBeSameAs(second.ServiceProvider.GetRequiredService<INavigator>());
        scope.ServiceProvider.GetRequiredService<IDialogService>().Should().BeSameAs(root.Dialogs);
        scope.ServiceProvider.GetRequiredService<IToastService>().Should().BeSameAs(root.Toasts);
    }

    [AvaloniaFact]
    public async Task TypedReplace_SameContractInRegionAndWindow_ReplacesOnlyOnePage()
    {
        // Arrange
        await using var f = new RegionFixture();
        INavigator reader = f.Reader;
        await reader.PushAsync(AppShellPages.RegionMessage, 1).WaitAsync(RegionFixture.Timeout);
        await reader.PushAsync(AppShellPages.RegionMessage, 2).WaitAsync(RegionFixture.Timeout);

        // Act
        var result = await reader.ReplaceAsync(AppShellPages.RegionMessage, 3).WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        f.Host.StackDepth.Should().Be(2);
        f.Host.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which.Number.Should().Be(3);
        (await reader.GoBackAsync()).Should().Be(NavigationResult.Completed);
        f.Host.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which.Number.Should().Be(1);
        var root = reader.Root.Should().BeAssignableTo<INavigator>().Which;
        (await root.PushAsync(AppShellPages.RegionMessage, 4)).Should().Be(NavigationResult.Completed);
        f.Window.Section.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which.Number.Should()
            .Be(4);
    }

    [AvaloniaFact]
    public async Task PushViewModel_ReadyInstance_UsesTitleAndGuard()
    {
        // Arrange
        await using var f = new RegionFixture();
        var model = new object();
        var navigation = f.Root;

        // Act
        await navigation.PushViewModelAsync(model, title: "edit", canLeave: _ => ValueTask.FromResult(false))
            .WaitAsync(RegionFixture.Timeout);
        var back = await navigation.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        back.Should().Be(NavigationResult.Rejected);
        f.Window.Section.CurrentPage!.Header.Should().Be("edit");
        navigation.Current.CurrentContent.Should().BeSameAs(model);
    }

    [AvaloniaFact]
    public async Task DeepLink_AfterOwnerRemoval_UsesNewOwnerWithoutStaleReferences()
    {
        // Arrange
        await using var f = new RegionFixture();
        var created = new List<NavigationRegion>();
        var links = new ShellDeepLinks().MapRegion("mail://inbox/{id}", AppShellPages.RegionMessage, f.Root, () =>
        {
            var region = new NavigationRegion();
            created.Add(region);
            var view = new NavigationPage { PageTransition = null };
            AppShell.SetRegion(view, region);
            return (region, new ShellPageRequest(new Grid { Children = { view } }));
        });

        // Act
        var first = await links.OpenAsync(new Uri("mail://inbox/1")).WaitAsync(RegionFixture.Timeout);
        var close = await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);
        await f.Window.Session.WhenPagesReleasedAsync().WaitAsync(RegionFixture.Timeout);
        var second = await links.OpenAsync(new Uri("mail://inbox/2")).WaitAsync(RegionFixture.Timeout);

        // Assert
        first.Should().Be(NavigationResult.Completed);
        close.Should().Be(NavigationResult.Completed);
        second.Should().Be(NavigationResult.Completed);
        created.Should().HaveCount(2);
        created[0].Should().NotBeSameAs(created[1]);
        f.Window.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task NarrowContracts_KeepNavigationLocalToRegion()
    {
        // Arrange
        await using var f = new RegionFixture();
        IPageNavigator pages = f.Reader;
        IBackNavigator back = f.Reader;
        var start = f.Window.Section.CurrentPage;

        // Act
        await pages.PushAsync(new ShellPageRequest("first")).WaitAsync(RegionFixture.Timeout);
        await pages.PushAsync(new ShellPageRequest("second")).WaitAsync(RegionFixture.Timeout);
        back.CanGoBack.Should().BeTrue();
        var result = await back.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        f.Reader.Current.CurrentContent.Should().Be("first");
        f.Window.Section.CurrentPage.Should().BeSameAs(start);
    }

    [AvaloniaFact]
    public async Task NarrowNavigators_TypedRequestsAndResults_StayInTheActiveRegion()
    {
        // Arrange
        await using var fixture = new RegionFixture();
        IPageNavigator pages = fixture.Reader;
        IPageResultNavigator results = fixture.Reader;
        var start = fixture.Window.Section.CurrentPage;

        // Act
        var push = await pages.PushAsync(AppShellPages.RegionMessage, 1).WaitAsync(RegionFixture.Timeout);
        var replace = await pages.ReplaceAsync(AppShellPages.RegionMessage, 2).WaitAsync(RegionFixture.Timeout);
        var reset = await pages.ReplaceStackAsync(AppShellPages.RegionMessage, 3).WaitAsync(RegionFixture.Timeout);
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Host.Pushed += (_, _) => ready.TrySetResult();
        var pending = results.PushForResultAsync(AppShellPages.RegionPicker, 4);
        await ready.Task.WaitAsync(RegionFixture.Timeout);
        var picker = fixture.Host.CurrentPage!.DataContext.Should().BeOfType<RegionPickerViewModel>().Which;
        var closed = await picker.Context.CompleteAsync("selected").WaitAsync(RegionFixture.Timeout);
        var answer = await pending.WaitAsync(RegionFixture.Timeout);

        // Assert
        new[] { push, replace, reset, closed }.Should().OnlyContain(value => value == NavigationResult.Completed);
        answer.Should().Be(new ShellPageResult<string>.Completed("selected"));
        fixture.Host.CurrentPage!.DataContext.Should().BeOfType<RegionMessageViewModel>().Which.Number.Should().Be(3);
        fixture.Host.StackDepth.Should().Be(1);
        fixture.Window.Section.CurrentPage.Should().BeSameAs(start);
    }
}
