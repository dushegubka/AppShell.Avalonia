namespace AppShell.Avalonia.Tests.Navigation.Pages;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.Windows.Support;

public sealed class SingleOwnerTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RejectedDuplicate_DoesNotReleaseLiveResource(bool samePage)
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var resource = new WindowResource();
        object content = samePage ? new ContentPage() : "shared";
        var request = new ShellPageRequest(new ShellPageContent(content, Lifetime: resource));
        await f.Session.Navigation.PushAsync(request).WaitAsync(_timeout);
        var current = f.Section.CurrentPage;

        // Act
        var result = samePage
            ? await f.Session.Navigation.ReplaceAsync(request).WaitAsync(_timeout)
            : await f.Session.Navigation.PushAsync(new ShellPageContent(content, Lifetime: resource))
                .WaitAsync(_timeout);

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        f.Section.CurrentPage.Should().BeSameAs(current);
        resource.Disposals.Should().Be(0);
        await f.Session.Navigation.GoBackAsync().WaitAsync(_timeout);
        await f.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        resource.Disposals.Should().Be(1);
        (await f.Session.Navigation.PushAsync(request).WaitAsync(_timeout)).Should().Be(NavigationResult.Rejected);
        resource.Disposals.Should().Be(1);
    }
}
