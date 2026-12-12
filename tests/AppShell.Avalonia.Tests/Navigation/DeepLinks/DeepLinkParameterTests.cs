namespace AppShell.Avalonia.Tests.Navigation.DeepLinks;

using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Tests.Navigation.DeepLinks.Support;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class DeepLinkParameterTests
{
    [AvaloniaFact]
    public async Task QueryParameters_RespectDefaultsAliasesAndDuplicatePolicy()
    {
        await using var provider = new ServiceCollection().AddAppShellPages().BuildServiceProvider(true);
        await using var window = new ShellWindow(provider);
        var links = window.Navigation.DeepLinks();
        var store = Guid.NewGuid();
        var path = $"shop://stores/{store}/orders/12";
        var uri = new Uri(path + "?page=2&page=3");
        (await links.OpenDetailedAsync(uri)).Status.Should().Be(DeepLinkStatus.InvalidParameters);
        links.Options = links.Options with { Duplicates = DeepLinkDuplicates.Last };
        links.TryResolve(uri, out var match).Should().BeTrue();
        match!.Input.Should().Be(new OrderLink(store, 12, Page: 3));
        links.Options = links.Options with { Duplicates = DeepLinkDuplicates.First, IgnoreUnknownParameters = true };
        links.TryResolve(new Uri(uri + "&debug=1"), out var first).Should().BeTrue();
        first!.Input.Should().Be(new OrderLink(store, 12, Page: 2));
        links.CanOpen(new Uri(path + "?order_id=11")).Should().BeFalse();
        links.CanOpen(new Uri(path + "?coupon=bad")).Should().BeFalse();
        links.CanOpen(new Uri(path + "?day=9999")).Should().BeFalse();
        links.CanOpen(new Uri(path + "?groups=1&groups=bad")).Should().BeFalse();

        var input = new OrderLink(store, 12, "reviews", Coupon: new LinkCode(15), Groups: [1, 3]);
        var empty = new OrderLink(store, 42, Tag: [], Groups: []);
        var emptyUri = links.CreateUri(AppShellPages.OrderLink, empty, "app");
        links.TryResolve(emptyUri, out var emptyMatch).Should().BeTrue();
        emptyMatch!.Input.Should().BeEquivalentTo(empty);
        var receipt = new Uri("https://billing.example/reports/May%20sales?key=a%26b&lang=en#part");
        input = input with { ReceiptUrl = receipt };
        var generated = links.CreateUri(AppShellPages.OrderLink, input, "app");
        generated.AbsoluteUri.Should().Contain("Coupon=P15").And.Contain("Groups=1&Groups=3");
        links.TryResolve(generated, out var resolved).Should().BeTrue();
        resolved!.Input.Should().BeEquivalentTo(input);
        ((OrderLink)resolved.Input!).ReceiptUrl!.AbsoluteUri.Should().Be(receipt.AbsoluteUri);
        links.CanOpen(new Uri(path + "?receiptUrl=not-a-url")).Should().BeFalse();
        window.Section.NavigationStack.Should().ContainSingle();
    }

    [AvaloniaFact]
    public async Task GeneratedPage_RespectsSectionReuseAndLeaveGuard()
    {
        await using var provider = new ServiceCollection().AddAppShellPages().BuildServiceProvider(true);
        await using var window = new ShellWindow(provider);
        var uri = new Uri("store://flight/41");
        (await window.Navigation.OpenAsync(uri)).Should().Be(NavigationResult.Completed);
        var first = window.Section.CurrentPage;
        (await window.Navigation.OpenAsync(uri)).Should().Be(NavigationResult.Completed);
        window.Section.CurrentPage.Should().BeSameAs(first);
        window.Section.NavigationStack.Should().HaveCount(2);
        global::AppShell.Avalonia.Controls.AppShell.SetCanLeaveCommand(first!, new RefuseLeaveCommand());
        (await window.Navigation.OpenAsync(new Uri("store://flight/42"))).Should().Be(NavigationResult.Rejected);
        window.Section.CurrentPage.Should().BeSameAs(first);
    }
}
