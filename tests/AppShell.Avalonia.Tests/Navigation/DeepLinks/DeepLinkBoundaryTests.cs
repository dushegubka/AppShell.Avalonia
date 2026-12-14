namespace AppShell.Avalonia.Tests.Navigation.DeepLinks;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;

public sealed class DeepLinkBoundaryTests
{
    [Fact]
    public async Task ConfiguredLimits_ApplyToMapAsWellAsResolve()
    {
        var links = new ShellDeepLinks { Options = new DeepLinkOptions { MaxUriLength = 16 } };
        links.MapScalar<int>("store://items/{id}", static (_, _) => Task.FromResult(NavigationResult.Completed));
        var uri = new Uri("store://items/12345");
        links.CanOpen(uri).Should().BeFalse();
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
        links.CanOpen(new Uri(value, UriKind.Relative)).Should().BeFalse();
    }
}
