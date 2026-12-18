namespace AppShell.Avalonia.Tests.Navigation.DeepLinks;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;

public sealed class DeepLinkBoundaryTests
{
    [Theory]
    [InlineData(8192, true)]
    [InlineData(8193, false)]
    public async Task DefaultLimit_ScalarAndGeneralRoutesAgree(int length, bool accepted)
    {
        // Arrange
        const string Prefix = "store://items/";
        var uri = new Uri(Prefix + new string('a', length - Prefix.Length));
        var calls = 0;

        Task<NavigationResult> Open(string input, CancellationToken token)
        {
            calls++;
            return Task.FromResult(NavigationResult.Completed);
        }

        // Act
        foreach (var router in new[]
                 {
                     new ShellDeepLinks().MapScalar<string>(Prefix + "{id}", Open),
                     new ShellDeepLinks().MapRoute<string>(Prefix + "{id}", Open)
                 })
        {
            var result = await router.OpenAsync(uri, TestContext.Current.CancellationToken);
            var detailed = await router.OpenDetailedAsync(uri, TestContext.Current.CancellationToken);

            // Assert
            router.Matches(uri).Should().Be(accepted);
            result.Should().Be(accepted ? NavigationResult.Completed : NavigationResult.UnknownPage);
            detailed.Navigation.Should().Be(result);
        }

        calls.Should().Be(accepted ? 4 : 0);
    }

    [Fact]
    public async Task ConfiguredLimits_ApplyToMapAsWellAsResolve()
    {
        var links = new ShellDeepLinks { Options = new DeepLinkOptions { MaxUriLength = 16 } };
        links.MapScalar<int>("store://items/{id}", static (_, _) => Task.FromResult(NavigationResult.Completed));
        var uri = new Uri("store://items/12345");
        links.Matches(uri).Should().BeFalse();
        (await links.OpenAsync(uri, TestContext.Current.CancellationToken)).Should().Be(NavigationResult.UnknownPage);
    }

    [Fact]
    public async Task InterceptorCancellation_DoesNotOpenAndDoesNotRedirect()
    {
        using var lifetime = new CancellationTokenSource();
        var links = new ShellDeepLinks().MapRoute<int>("/users/{id}",
            static (_, _) => throw new InvalidOperationException());
        links.Intercept = (_, _) =>
        {
            lifetime.Cancel();
            return ValueTask.FromResult(DeepLinkDecision.Allow);
        };

        Func<Task> open = () => links.OpenAsync(new Uri("/users/17", UriKind.Relative), lifetime.Token);
        await open.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public void Registration_RejectsAmbiguousPatternsBeforeChangingTheRouter()
    {
        var links = new ShellDeepLinks().MapRoute<int>("/orders/{number:int}", static (_, _) =>
            Task.FromResult(NavigationResult.Completed));
        Action ambiguous = () => links.MapRoute<long>("/orders/{id:long}", static (_, _) =>
            Task.FromResult(NavigationResult.Completed));
        ambiguous.Should().Throw<ArgumentException>();
        links.MapRoute<Guid>("/orders/{id:guid}", static (_, _) => Task.FromResult(NavigationResult.Completed));
        links.TryResolve(new Uri("/orders/00000000000000000000000000000000", UriKind.Relative), out var number)
            .Should().BeTrue();
        number!.Input.Should().Be(0);
        links.TryResolve(new Uri("/orders/" + Guid.Empty, UriKind.Relative), out var guid).Should().BeTrue();
        guid!.Input.Should().Be(Guid.Empty);
    }

    [Theory]
    [InlineData("/files//")]
    [InlineData("/files/path/")]
    [InlineData("/files/a/%2e%2e/b")]
    [InlineData("/files/%2f")]
    [InlineData("/files/%252f")]
    [InlineData("/files/a%00b")]
    [InlineData("/files/foo%")]
    [InlineData("//files/a")]
    public void MalformedTail_IsRejected(string value)
    {
        var links = new ShellDeepLinks().MapRoute<string>("/files/{*rest}", static (_, _) =>
            Task.FromResult(NavigationResult.Completed));
        links.Matches(new Uri(value, UriKind.Relative)).Should().BeFalse();
    }
}
