namespace AppShell.Avalonia.Generators.Tests.Navigation;

using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class RootNamespaceTests
{
    private const string Source = """
                                  using AppShell.Avalonia.Navigation.Registration;
                                  [AppShellPage<Order>(ExportTo = "OrderTargets")]
                                  internal sealed class OrderPage : Avalonia.Controls.ContentPage { }
                                  internal sealed class Order { }
                                  """;

    [Theory]
    [InlineData("Company.class", "Company.class")]
    [InlineData("Company.@class", "Company.class")]
    [InlineData("@Company.Product", "Company.Product")]
    [InlineData("Company.invalid-name", "AppShellGenerated")]
    [InlineData("Company..Orders", "AppShellGenerated")]
    public void Registration_RootNamespace_CompilesAndExportsExpectedType(string root, string metadataName)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var source = NavigationApiTests.CompileSource(Source);
        var driver = CreateDriver(root);

        // Act
        driver.RunGeneratorsAndUpdateCompilation(source, out var output, out var diagnostics, token);

        // Assert
        diagnostics.Should().BeEmpty();
        output.GetDiagnostics(token).Should().NotContain(item => item.Severity == DiagnosticSeverity.Error);
        output.GetTypeByMetadataName(metadataName + ".OrderTargets").Should().NotBeNull();
    }

    [Theory]
    [InlineData("Company.class")]
    [InlineData("Company.@class")]
    [InlineData("Company.cla\u200Css")]
    public void Export_EscapedNamespace_ReportsCollisionOnTheAttribute(string root)
    {
        // Arrange
        var source = NavigationApiTests.CompileSource(Source + "\nnamespace Company.@class { class OrderTargets { } }");
        var token = TestContext.Current.CancellationToken;
        var driver = CreateDriver(root);

        // Act
        driver.RunGeneratorsAndUpdateCompilation(source, out var output, out var diagnostics, token);

        // Assert
        diagnostics.Should().ContainSingle(item => item.Id == "ASHELL031" && item.Location.IsInSource);
        output.GetDiagnostics(token).Should().NotContain(item => item.Severity == DiagnosticSeverity.Error);
    }

    private static GeneratorDriver CreateDriver(string root) =>
        CSharpGeneratorDriver.Create([new AppShellPageGenerator().AsSourceGenerator()],
            optionsProvider: new RootNamespaceProvider(root));
}
