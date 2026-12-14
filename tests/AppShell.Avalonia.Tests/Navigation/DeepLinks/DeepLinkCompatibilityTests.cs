namespace AppShell.Avalonia.Tests.Navigation.DeepLinks;

using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;

public sealed class DeepLinkCompatibilityTests
{
    [global::Avalonia.Headless.XUnit.AvaloniaFact]
    public async Task ReverseMapping_RoundTripsOriginalEscapedSegments()
    {
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        var links = new ShellDeepLinks(window.Navigation)
            .MapPage("store://items/old//{key}", AppShellPages.TicketScanner);
        var uri = links.CreateUri(AppShellPages.TicketScanner, "%20");
        uri.AbsoluteUri.Should().Be("store://items/old//%2520");
        links.TryResolve(uri, out var match).Should().BeTrue();
        match!.Input.Should().Be("%20");
    }

    [Fact]
    public async Task OriginalMap_DoesNotChangeWhenNewRoutesAreRegistered()
    {
        var links = new ShellDeepLinks().MapScalar<string>("store://items/old//{key}", static (value, _) =>
            Task.FromResult(value == "%20" ? NavigationResult.Completed : NavigationResult.Rejected));
        var uri = new Uri("store://items/old//%2520");
        var token = TestContext.Current.CancellationToken;
        (await links.OpenAsync(uri, token)).Should().Be(NavigationResult.Completed);
        links.Options = new DeepLinkOptions();
        links.MapRoute("/other", static (_, _) => Task.FromResult(NavigationResult.Completed));

        links.CanOpen(uri).Should().BeTrue();
        (await links.OpenAsync(uri, token)).Should().Be(NavigationResult.Completed);
        (await links.OpenDetailedAsync(uri, token)).Navigation.Should().Be(NavigationResult.Completed);
    }

    [Theory]
    [InlineData("/orders/{id}")]
    [InlineData("shop://orders/{id}/details")]
    [InlineData("shop://orders/{id}/{more}")]
    public void Map_PreservesTheOriginalPatternContract(string pattern)
    {
        var links = new ShellDeepLinks();
        Action map = () => links.MapScalar<int>(pattern, static (_, _) => Task.FromResult(NavigationResult.Completed));
        map.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void OpenAsync_PreservesSynchronousValidationAndExceptions()
    {
        var links = new ShellDeepLinks().MapScalar<int>("store://items/{id}", static (_, _) =>
            throw new InvalidOperationException());
        Action missing = () => _ = links.OpenAsync(null!, new CancellationToken(true));
        Action handler = () => _ = links.OpenAsync(new Uri("store://items/2"), TestContext.Current.CancellationToken);

        missing.Should().Throw<ArgumentNullException>();
        handler.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public async Task OriginalMap_PreservesEscapedPathsAndDoesNotAcceptQueries()
    {
        var links = new ShellDeepLinks().MapScalar<string>("store://items/saved%20list/{key}",
            static (_, _) => Task.FromResult(NavigationResult.Completed));
        var token = TestContext.Current.CancellationToken;
        (await links.OpenAsync(new Uri("store://items/saved%20list/phone"), token)).Should()
            .Be(NavigationResult.Completed);
        (await links.OpenAsync(new Uri("store://items/saved%20list/phone?extra=1"), token)).Should()
            .Be(NavigationResult.UnknownPage);
    }
}
