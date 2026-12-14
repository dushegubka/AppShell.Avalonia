namespace AppShell.Avalonia.Tests.Navigation.ViewModels;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class DeepLinkTests
{
    [AvaloniaFact]
    public async Task DeepLinks_WithoutDi_RejectDuplicatesAndRespectCancellation()
    {
        // Arrange
        var opened = 0;
        var routes = new ShellDeepLinks().MapScalar<int>("sample://items/{id}", (id, _) =>
        {
            opened = id;
            return Task.FromResult(NavigationResult.Completed);
        });
        var uri = new Uri("sample://items/27");

        // Act
        Action duplicate = () => routes.MapScalar<int>("sample://items/{other}",
            static (_, _) => Task.FromResult(NavigationResult.Completed));
        var skipped = routes.OpenAsync(uri, new CancellationToken(true));

        // Assert
        duplicate.Should().Throw<ArgumentException>();
        skipped.IsCanceled.Should().BeTrue();
        opened.Should().Be(0);
        (await routes.OpenAsync(uri)).Should().Be(NavigationResult.Completed);
        opened.Should().Be(27);
    }

    [AvaloniaFact]
    public async Task DeepLinks_ValidateTheOriginAndTypedInputBeforeOpeningGeneratedPages()
    {
        // Arrange
        await using var services =
            new ServiceCollection().AddAppShell().BuildServiceProvider(validateScopes: true);
        await using var window = new ShellWindow(services);
        var links = new ShellDeepLinks(window.Navigation)
            .MapPage("travel://flights/{number}", AppShellPages.FlightStatus)
            .MapPage("travel://scan/{format}", AppShellPages.TicketScanner);

        // Act
        foreach (var invalid in new[]
                 {
                     "https://flights/42", "travel://other/42", "travel://flights/abc",
                     "travel://flights/42/5", "travel://flights/4%2F2", "travel://me@flights/1", "relative",
                     "travel://scan/QR code", "travel://scan/BAD%ZZ", "travel://scan/QR?key=1"
                 })
        {
            (await links.OpenAsync(new Uri(invalid, UriKind.RelativeOrAbsolute))).Should()
                .Be(NavigationResult.UnknownPage);
        }

        // Assert
        window.Section.NavigationStack.Should().ContainSingle();
        (await links.OpenAsync(new Uri("travel://flights/422"))).Should().Be(NavigationResult.Completed);
        window.Section.CurrentPage!.DataContext.Should().BeOfType<FlightStatusViewModel>()
            .Which.FlightNumber.Should().Be(422);
        (await links.OpenAsync(new Uri("travel://scan/QR%20code"))).Should().Be(NavigationResult.Completed);
        window.Section.CurrentPage!.DataContext.Should().BeOfType<TicketScannerViewModel>()
            .Which.Format.Should().Be("QR code");
    }
}
