namespace AppShell.Avalonia.Tests.Navigation.DeepLinks;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;

public sealed class DeepLinkPathTests
{
    [Theory]
    [InlineData("temp/../orders/42")]
    [InlineData("orders/./42")]
    [InlineData("temp/%2e%2e/orders/42")]
    [InlineData("orders/%2E/42")]
    public async Task Scalar_RejectsDotSegmentsBeforeUriNormalization(string path)
    {
        // Arrange
        var calls = 0;
        var links = new ShellDeepLinks().MapScalar<string>("https://example.org/orders/{id}", (_, _) =>
        {
            calls++;
            return Task.FromResult(NavigationResult.Completed);
        });
        var uri = new Uri("https://example.org/" + path);
        var token = TestContext.Current.CancellationToken;

        // Act
        var simple = await links.OpenAsync(uri, token);
        var detailed = await links.OpenDetailedAsync(uri, token);

        // Assert
        simple.Should().Be(NavigationResult.UnknownPage);
        detailed.Status.Should().Be(DeepLinkStatus.InvalidParameters);
        links.Matches(uri).Should().BeFalse();
        calls.Should().Be(0);
    }

    [Theory]
    [InlineData("orders/%2520", false, false, true)]
    [InlineData("Orders/%2520", true, false, true)]
    [InlineData("orders/%2520/", false, true, true)]
    [InlineData("Orders/%2520/", true, true, true)]
    [InlineData("Orders/%2520", false, true, false)]
    [InlineData("orders/%2520/", true, false, false)]
    [InlineData("orders/%2520//", true, true, false)]
    public async Task Scalar_EscapedValueRespectsPathOptions(string path, bool ignoreCase,
        bool ignoreTrailingSlash, bool accepted)
    {
        // Arrange
        string? actual = null;
        var links = new ShellDeepLinks
        {
            Options = new DeepLinkOptions { IgnoreCase = ignoreCase, IgnoreTrailingSlash = ignoreTrailingSlash }
        };
        links.MapScalar<string>("https://example.org/orders/{id}", (id, _) =>
        {
            actual = id;
            return Task.FromResult(NavigationResult.Completed);
        });
        var uri = new Uri("https://example.org/" + path);

        // Act
        var result = await links.OpenAsync(uri, TestContext.Current.CancellationToken);

        // Assert
        links.Matches(uri).Should().Be(accepted);
        result.Should().Be(accepted ? NavigationResult.Completed : NavigationResult.UnknownPage);
        actual.Should().Be(accepted ? "%20" : null);
    }

    [Fact]
    public void IgnoreTrailingSlash_RejectsSlashBeforeFragment()
    {
        var links = new ShellDeepLinks { Options = new DeepLinkOptions { IgnoreTrailingSlash = true } };

        Action register = () => links.MapRoute("/orders/#print", static (_, _) =>
            Task.FromResult(NavigationResult.Completed));

        register.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void IgnoreTrailingSlash_PreservesSlashWithinFragment()
    {
        var links = new ShellDeepLinks { Options = new DeepLinkOptions { IgnoreTrailingSlash = true } };

        links.MapRoute("/orders#print/", static (_, _) => Task.FromResult(NavigationResult.Completed));

        links.Matches(new Uri("/orders#print/", UriKind.Relative)).Should().BeTrue();
        links.Matches(new Uri("/orders#print", UriKind.Relative)).Should().BeFalse();
    }
}
