namespace AppShell.Avalonia.Tests.Navigation.DeepLinks;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;

public sealed class DeepLinkRouterTests
{
    [Theory]
    [InlineData("/report?month=xyz")]
    [InlineData("/report?MONTH=12")]
    [InlineData("/report/2026?month=12")]
    public async Task OptionalPath_QueryCannotSupplySkippedSegments(string address)
    {
        // Arrange
        var calls = 0;
        var links = new ShellDeepLinks().MapRoute("/report/{year:int?}/{month:int?}", (_, _) =>
        {
            calls++;
            return Task.FromResult(NavigationResult.Completed);
        });

        // Act
        var result = await links
            .OpenDetailedAsync(new Uri(address, UriKind.Relative), TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        // Assert
        result.Status.Should().Be(DeepLinkStatus.InvalidParameters);
        calls.Should().Be(0);
    }

    [Theory]
    [InlineData("reports/Case", true, false, true)]
    [InlineData("Reports/Case/", false, true, true)]
    [InlineData("reports/Case/", true, true, true)]
    [InlineData("reports/Case", false, false, false)]
    [InlineData("Reports/Case/", false, false, false)]
    [InlineData("Reports/Case//", true, true, false)]
    public async Task Scalar_HonorsTheSamePathOptionsAsRoutes(string path, bool ignoreCase,
        bool ignoreTrailingSlash, bool accepted)
    {
        // Arrange
        const string Pattern = "store://host/Reports/{id}";
        string? actual = null;
        var options = new DeepLinkOptions { IgnoreCase = ignoreCase, IgnoreTrailingSlash = ignoreTrailingSlash };
        var scalar = new ShellDeepLinks { Options = options }.MapScalar<string>(Pattern, (id, _) =>
        {
            actual = id;
            return Task.FromResult(NavigationResult.Completed);
        });
        var routes = new ShellDeepLinks { Options = options }.MapRoute<string>(Pattern,
            static (_, _) => Task.FromResult(NavigationResult.Completed));
        var uri = new Uri("store://host/" + path);

        // Act
        var result = await scalar.OpenAsync(uri, TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        // Assert
        routes.Matches(uri).Should().Be(accepted);
        scalar.Matches(uri).Should().Be(accepted);
        result.Should().Be(accepted ? NavigationResult.Completed : NavigationResult.UnknownPage);
        actual.Should().Be(accepted ? "Case" : null);
    }

    [Fact]
    public async Task Matches_RecognizesThePatternWithoutAuthorizingOrOpeningIt()
    {
        // Arrange
        var calls = 0;
        var uri = new Uri("orders://details/42");
        var links = new ShellDeepLinks().MapRoute<int>("orders://details/{id}", (_, _) =>
        {
            calls++;
            return Task.FromResult(NavigationResult.Completed);
        });
        var intercepted = 0;
        links.Intercept = (_, _) =>
        {
            intercepted++;
            return ValueTask.FromResult(DeepLinkDecision.Reject);
        };

        // Act
        var match = links.Matches(uri);
        intercepted.Should().Be(0);
        var outcome = await links.OpenDetailedAsync(uri, TestContext.Current.CancellationToken)
            .WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        // Assert
        match.Should().BeTrue();
        intercepted.Should().Be(1);
        calls.Should().Be(0);
        outcome.Status.Should().Be(DeepLinkStatus.Rejected);
    }

    [Fact]
    public void Indexer_MatchesWithoutOpening()
    {
        // Arrange
        var hits = 0;
        var links = new ShellDeepLinks().MapRoute<int>("mail://inbox/{id}", (_, _) =>
        {
            hits++;
            return Task.FromResult(NavigationResult.Completed);
        });

        // Act
        var match = links[new Uri("mail://inbox/42")];
        var missing = links[new Uri("mail://missing/42")];

        // Assert
        match!.Input.Should().Be(42);
        missing.Should().BeNull();
        hits.Should().Be(0);
    }

    [Fact]
    public void InvalidViewModel_AndNullableInput_AreDistinguished()
    {
        var links = new ShellDeepLinks().MapRoute("/search/{id?}",
            new DeepLinkBinding<int?>(values => values.Has("id") ? values.Get<int>("id") : null),
            static (_, _) => Task.FromResult(NavigationResult.Completed));
        links.TryResolve(new Uri("/search", UriKind.Relative), out var match).Should().BeTrue();
        match!.Input.Should().BeNull();
        links.MapRoute("/count/{value:int}", new DeepLinkBinding<int>(values =>
        {
            var count = values.Get<int>("value");
            ArgumentOutOfRangeException.ThrowIfNegative(count);
            return count;
        }), static (_, _) => Task.FromResult(NavigationResult.Completed));
        links.Matches(new Uri("/count/-1", UriKind.Relative)).Should().BeFalse();
    }

    [Fact]
    public async Task RelativeLinks_RankLiteralsAndSupportUnregistration()
    {
        var opened = string.Empty;
        var links = new ShellDeepLinks().MapRoute<string>("/items/{id}", (id, _) =>
        {
            opened = id;
            return Task.FromResult(NavigationResult.Completed);
        });
        links.MapRoute("/items/new", static (_, _) => Task.FromResult(NavigationResult.Rejected));
        var uri = new Uri("/items/new", UriKind.Relative);
        links.Matches(uri).Should().BeTrue();
        opened.Should().BeEmpty();

        (await links.OpenAsync(uri, TestContext.Current.CancellationToken)).Should().Be(NavigationResult.Rejected);
        links.Remove("/items/new").Should().BeTrue();
        (await links.OpenAsync(uri, TestContext.Current.CancellationToken)).Should().Be(NavigationResult.Completed);
        opened.Should().Be("new");
        links.Remove("/items/new").Should().BeFalse();
    }

    [Fact]
    public async Task Policy_CanRejectRedirectOrCancelBeforeOpening()
    {
        var calls = 0;
        var links = new ShellDeepLinks().MapScalar<int>("store://orders/{id}", (_, _) =>
        {
            calls++;
            return Task.FromResult(NavigationResult.Completed);
        });
        var uri = new Uri("store://orders/1");
        (await links.OpenDetailedAsync(new Uri("store://orders/bad"), TestContext.Current.CancellationToken))
            .Status.Should().Be(DeepLinkStatus.InvalidParameters);
        links.Intercept = static (_, _) => ValueTask.FromResult(DeepLinkDecision.Reject);
        (await links.OpenAsync(uri, TestContext.Current.CancellationToken)).Should().Be(NavigationResult.Rejected);
        calls.Should().Be(0);
        links.Intercept = static (match, _) => ValueTask.FromResult(match.Input is 1
            ? DeepLinkDecision.Redirect(new Uri("store://orders/2"))
            : DeepLinkDecision.Allow);
        (await links.OpenAsync(uri, TestContext.Current.CancellationToken)).Should().Be(NavigationResult.Completed);
        links.Intercept = (_, _) => ValueTask.FromResult(DeepLinkDecision.Redirect(uri));
        (await links.OpenDetailedAsync(uri, TestContext.Current.CancellationToken)).Status.Should()
            .Be(DeepLinkStatus.RedirectLoop);
        calls.Should().Be(1);
    }

    [Theory]
    [InlineData("https://store.example:88/products/1")]
    [InlineData("https://bad@store.example/products/1")]
    [InlineData("https://store.example/products/%252F")]
    [InlineData("https://store.example/products/%FF")]
    [InlineData("https://store.example/products/%2e%2e/products/1")]
    [InlineData("https://store.example/products/%5C")]
    [InlineData("https://store.example/products/1?ignored=1")]
    [InlineData("https://store.example/products/1#fragment")]
    public void InvalidInput_NeverInvokesAHandler(string text)
    {
        var links = new ShellDeepLinks().MapRoute<string>("https://store.example/products/{key}", static (_, _) =>
            throw new InvalidOperationException());
        links.Matches(new Uri(text)).Should().BeFalse();
    }

    [Fact]
    public void MultipleSegments_OptionalQueryAndCatchAll_AreDecodedOnce()
    {
        var links = new ShellDeepLinks().MapRoute("/files/{root}/{*path}#ref", static (_, _) =>
            Task.FromResult(NavigationResult.Completed));
        var uri = new Uri("/files/shared/report%20one/a%2Bb#ref", UriKind.Relative);
        links.TryResolve(uri, out var match).Should().BeTrue();
        match!.Values.Get<string>("path").Should().Be("report one/a+b");
        match.Values.Get<string>("root").Should().Be("shared");
    }

    [Fact]
    public void LimitsCaseAndSlashes_AreScopedToRouter()
    {
        var links = new ShellDeepLinks
        {
            Options = new DeepLinkOptions
                { IgnoreCase = true, IgnoreTrailingSlash = true, MaxUriLength = 28, MaxParameters = 1 }
        };
        links.MapRoute<int>("/users/{id:int}", static (_, _) => Task.FromResult(NavigationResult.Completed));
        links.Matches(new Uri("/Users/12/", UriKind.Relative)).Should().BeTrue();
        links.Matches(new Uri("/users/000000000000000000000000000001", UriKind.Relative)).Should().BeFalse();
        links.Matches(new Uri("/users/1?a=b", UriKind.Relative)).Should().BeFalse();
    }
}
