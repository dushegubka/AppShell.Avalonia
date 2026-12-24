namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;
using Microsoft.Extensions.DependencyInjection;

public sealed class PageIdentityTests
{
    [AvaloniaTheory]
    [InlineData(ShellPageReuse.ReuseCurrent)]
    [InlineData(ShellPageReuse.PopToExisting)]
    public async Task Reuse_DifferentAddressesWithSameInput_KeepsBothPages(ShellPageReuse reuse)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var first = Target("first");
        var second = Target("second");
        var options = new PageOptions { Key = new ShellPageKey(42), Reuse = reuse };
        await nav.PushAsync(first, 42, options).WaitAsync(PageScopeNavigationFixture.Timeout);
        var original = f.Section.CurrentPage;

        // Act
        var opened = await nav.PushAsync(second, 42, options).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        opened.Should().Be(NavigationResult.Completed);
        nav.Current.CurrentContent.Should().Be("second");
        f.Section.StackDepth.Should().Be(3);
        if (reuse == ShellPageReuse.PopToExisting)
        {
            await nav.PushAsync(first, 42, options).WaitAsync(PageScopeNavigationFixture.Timeout);
            f.Section.CurrentPage.Should().BeSameAs(original);
            f.Section.StackDepth.Should().Be(2);
        }
    }

    [AvaloniaFact]
    public async Task Reuse_RegisteredAddressAndLink_MatchOnlyTheSamePage()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        var nav = window.Navigation;
        var options = PageOptions.ReuseExisting(42);
        await nav.PushAsync(AppShellPages.FlightStatus, 42, options).WaitAsync(PageScopeNavigationFixture.Timeout);
        var flight = window.Section.CurrentPage;
        var links = new ShellDeepLinks(nav).MapPage("review://flights/{number}", AppShellPages.FlightStatus, options);

        // Act
        await nav.PushAsync(AppShellPages.RegionMessage, 42, options).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        window.Section.CurrentPage.Should().NotBeSameAs(flight);
        window.Section.StackDepth.Should().Be(3);
        var result = await links.OpenAsync(new Uri("review://flights/42"))
            .WaitAsync(PageScopeNavigationFixture.Timeout);
        result.Should().Be(NavigationResult.Completed);
        window.Section.CurrentPage.Should().BeSameAs(flight);
        window.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Join_IndependentFactoriesForSameViewModel_DoNotSharePendingResult()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var ready = new TaskCompletionSource<ShellPageContent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var active = nav.PushAsync(new ShellPageRequest(token =>
            new ValueTask<ShellPageContent>(ready.Task.WaitAsync(token))));
        var options = PageOptions.JoinDuplicates(42);

        // Act
        var first = nav.PushAsync(Target("first"), 42, options);
        var second = nav.PushAsync(Target("second"), 42, options);
        ready.TrySetResult(new ShellPageContent("busy"));
        var results = await Task.WhenAll(active, first, second).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        results.Should().OnlyContain(value => value == NavigationResult.Completed);
        f.Section.StackDepth.Should().Be(4);
        nav.Current.CurrentContent.Should().Be("second");
    }

    [AvaloniaFact]
    public async Task Reuse_AfterReinsertingASection_DistinguishesTargets()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        var options = PageOptions.ReuseExisting(42);
        var target = Target("first");
        await nav.PushAsync(target, 42, options).WaitAsync(PageScopeNavigationFixture.Timeout);
        var first = f.Section.CurrentPage;
        f.Shell.Items.Remove(f.Section);
        f.Shell.Items.Add(f.Section);
        await nav.SelectSectionAsync(new ShellSectionId("main"))
            .WaitAsync(PageScopeNavigationFixture.Timeout);

        // Act
        await nav.PushAsync(target, 42, options).WaitAsync(PageScopeNavigationFixture.Timeout);
        f.Section.CurrentPage.Should().BeSameAs(first);
        await nav.PushAsync(Target("second"), 42, options).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        nav.Current.CurrentContent.Should().Be("second");
        f.Section.StackDepth.Should().Be(3);
    }

    private static ShellPageTarget<int> Target(string label) =>
        ShellPageTarget<int>.Create<string>((_, _) => label, text => new ContentPage { Content = text });
}
