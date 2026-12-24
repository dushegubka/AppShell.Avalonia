namespace AppShell.Avalonia.Tests.Navigation.Regions;

using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;
using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Registration;
using Microsoft.Extensions.DependencyInjection;

public sealed class NavigationServiceTests
{
    [AvaloniaFact]
    public async Task Links_FailedRegistration_DoesNotPoisonTheNextAttempt()
    {
        // Arrange
        var fail = true;
        await using var container = new ServiceCollection().AddAppShell(options => options.AddLinks(links =>
        {
            links.MapRoute("/manual", static (_, _) => Task.FromResult(NavigationResult.Completed));
            if (fail)
            {
                fail = false;
                throw new FormatException();
            }
        })).BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        var navigator = window.Navigation;

        // Act
        Action first = () => _ = navigator.Links;

        // Assert
        first.Should().Throw<FormatException>();
        navigator.Links.Matches(new Uri("/manual", UriKind.Relative)).Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Push_ExplicitAddressWithoutInput_DoesNotUseUnrelatedDiFactory()
    {
        // Arrange
        await using var container = new ServiceCollection().AddAppShell().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        var target = ShellPageTarget.Create<GeneratedEditorViewModel>(_ => new GeneratedEditorViewModel(),
            viewModel => new ContentPage { DataContext = viewModel });

        // Act
        var opened = await window.Navigation.PushAsync(target).WaitAsync(RegionFixture.Timeout);

        // Assert
        opened.Should().Be(NavigationResult.Completed);
        window.Section.CurrentPage.Should().BeOfType<ContentPage>();
        var viewModel = window.Section.CurrentPage!.DataContext.Should().BeOfType<GeneratedEditorViewModel>().Which;
        await window.Navigation.GoBackAsync().WaitAsync(RegionFixture.Timeout);
        viewModel.IsDisposed.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Links_BeforeAttachment_PreservesManualRoutesAndLoadsWindowRoutesOnce()
    {
        // Arrange
        await using var container = new ServiceCollection().AddAppShell().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(container);
        var child = new NavigationRegion();
        var router = child.Links;
        router.MapRoute("/local", static (_, _) => Task.FromResult(NavigationResult.Completed));
        var host = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(host, child);

        // Act
        ((ContentPage)window.Section.CurrentPage!).Content = new Grid { Children = { host } };

        // Assert
        child.Links.Should().BeSameAs(router);
        router.Matches(new Uri("/local", UriKind.Relative)).Should().BeTrue();
        router.Matches(new Uri("store://flight/74")).Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task DirectPage_ConstructorInjection_ResolvesTheOwningWindow()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell().AddScoped<InjectionPage>()
            .BuildServiceProvider(validateScopes: true);
        await using var scope = services.CreateAsyncScope();
        var session = scope.ServiceProvider
            .GetRequiredService<global::AppShell.Avalonia.Navigation.Session.AppShellSession>();
        await using var window =
            new global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support.ShellWindow(services);

        // Act
        await window.Session.Navigation.PushAsync<InjectionPage>().WaitAsync(RegionFixture.Timeout);
        var page = window.Section.CurrentPage.Should().BeOfType<InjectionPage>().Which;
        var result = await page.NavigationService.PushAsync(AppShellPages.RegionMessage, 8)
            .WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        page.NavigationService.Should().BeSameAs(window.Navigation);
        window.Section.StackDepth.Should().Be(3);
        session.Navigation.Current.CurrentContent.Should().BeNull();
    }
}
