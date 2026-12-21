namespace AppShell.Avalonia.Tests.Navigation.DeepLinks;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;

public sealed class DefaultResultTests
{
    [Fact]
    public void DefaultLink_DoesNotRepresentASuccessfulOpening()
    {
        // Arrange
        var link = default(DeepLinkResult);
        var typed = new DeepLinkResult<int>(link);

        // Act
        var opening = typed.Opening;

        // Assert
        link.Status.Should().Be(DeepLinkStatus.Unspecified);
        link.Navigation.Should().Be(NavigationResult.Unspecified);
        opening.Should().Be(link);
        typed.Form.Should().BeNull();
        typed.Page.Should().BeNull();
    }
}
