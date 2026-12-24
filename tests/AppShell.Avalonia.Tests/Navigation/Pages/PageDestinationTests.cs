namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;
using Microsoft.Extensions.DependencyInjection;

public sealed class PageDestinationTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SharedPageType_UsesTheFactoryOfTheSelectedViewModel(bool byAddress)
    {
        // Arrange
        var first = ShellPageTarget.ForRegistration<Version>();
        var second = ShellPageTarget.ForRegistration<Uri>();
        var requested = new Uri("store://orders/1");
        await using var services = new ServiceCollection()
            .AddScoped(_ => new Version(1, 0))
            .AddScoped(_ => requested)
            .AddAppShellSession(pages =>
            {
                pages.MapWithPageScope<Version, ContentPage>(first,
                    (_, viewModel) => new ContentPage { DataContext = viewModel });
                pages.MapWithPageScope<Uri, ContentPage>(second, (_, viewModel) => new ContentPage { DataContext = viewModel });
            }).BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);

        // Act
        var opening = byAddress ? window.Navigation.PushAsync(second) : window.Navigation.PushViewModelAsync<Uri>();

        // Assert
        (await opening.WaitAsync(PageScopeNavigationFixture.Timeout)).Should().Be(NavigationResult.Completed);
        window.Section.CurrentPage!.DataContext.Should().BeSameAs(requested);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Reuse_SameViewTypeWithDifferentViewModelFactories_DistinguishesMappings(bool scoped)
    {
        // Arrange
        var services = new ServiceCollection().AddAppShellSession(pages =>
        {
            if (scoped)
            {
                pages.MapWithPageScope<Version, ContentPage>(ShellPageTarget.ForRegistration<Version>(),
                    (_, viewModel) => new ContentPage { DataContext = viewModel });
                pages.MapWithPageScope<Uri, ContentPage>(ShellPageTarget.ForRegistration<Uri>(),
                    (_, viewModel) => new ContentPage { DataContext = viewModel });
                return;
            }

            pages.Map<Version, ContentPage>(viewModel => new ContentPage { DataContext = viewModel });
            pages.Map<Uri, ContentPage>(viewModel => new ContentPage { DataContext = viewModel });
        });
        await using var container = services.BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        var options = PageOptions.ReuseExisting(1);
        var second = new Uri("store://orders/1");
        await window.Navigation.PushViewModelAsync(new Version(1, 0), options)
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Act
        await window.Navigation.PushViewModelAsync(second, options).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        window.Section.CurrentPage!.DataContext.Should().BeSameAs(second);
        window.Section.StackDepth.Should().Be(3);
    }

    [AvaloniaFact]
    public async Task Reuse_InstanceWithoutFactory_DoesNotMatchARegisteredPage()
    {
        // Arrange
        var services = new ServiceCollection().AddScoped(static _ => new RegisteredPage("registered"))
            .AddAppShellSession(pages => pages.Map<Version, RegisteredPage>());
        await using var container = services.BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        var options = PageOptions.ReuseExisting(1);
        await window.Navigation.PushViewModelAsync(new Version(1, 0), options)
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Act
        await window.Navigation.PushAsync<RegisteredPage>(options).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        window.Section.CurrentPage.Should().BeOfType<RegisteredPage>();
        window.Section.StackDepth.Should().Be(3);
    }

    [AvaloniaFact]
    public async Task Reuse_ActivePage_DoesNotRetainTheTargetFactory()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var probe = new CollectionProbe();

        // Act
        await OpenAsync(f.Session.Navigation, probe).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await probe.VerifyReleasedAsync().WaitAsync(TimeSpan.FromSeconds(15));
        f.Section.StackDepth.Should().Be(2);
    }

    private static Task<NavigationResult> OpenAsync(INavigator nav, CollectionProbe probe)
    {
        var captured = new object();
        var target = ShellPageTarget.Create<string>(_ =>
        {
            GC.KeepAlive(captured);
            return "text";
        }, title => new ContentPage { Header = title });
        probe.Watch(target);
        probe.Watch(captured);
        return nav.PushAsync(target, PageOptions.ReuseExisting(1));
    }

    [AvaloniaFact]
    public async Task Reuse_ViewModelInstanceAndType_UseOneScopedRegistration()
    {
        // Arrange
        var services = new ServiceCollection().AddAppShellSession(pages =>
            pages.MapWithPageScope<Version, ContentPage>((_, viewModel) => new ContentPage { DataContext = viewModel }));
        await using var container = services.BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        var options = PageOptions.ReuseExisting(1);
        await window.Navigation.PushViewModelAsync(new Version(1, 0), options)
            .WaitAsync(PageScopeNavigationFixture.Timeout);
        var original = window.Section.CurrentPage;

        // Act
        await window.Navigation.PushViewModelAsync<Version>(options).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        window.Section.CurrentPage.Should().BeSameAs(original);
        window.Section.StackDepth.Should().Be(2);
    }
}
