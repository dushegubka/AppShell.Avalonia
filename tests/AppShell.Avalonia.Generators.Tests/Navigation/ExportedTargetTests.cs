namespace AppShell.Avalonia.Generators.Tests.Navigation;

using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class ExportedTargetTests
{
    [Fact]
    public void Consumer_CanUseOnlySelectedAddressesFromAnotherAssembly()
    {
        const string Module = """
                              using AppShell.Avalonia.Navigation.Registration;
                              using AppShell.Avalonia.Navigation.Pages;
                              using AppShell.Avalonia.Overlays.Registration;
                              using AppShell.Avalonia.Overlays.Results;
                              using Avalonia.Controls;

                              [AppShellPage<Order>(ExportTo = "OrderTargets", RestoreKey = "order.details", RestoreVersion = 2)]
                              internal sealed class OrderPage : ContentPage { }
                              internal sealed class Order { public Order(PageContext<int> context) { } }
                              [AppShellPage<Hidden>]
                              internal sealed class HiddenPage : ContentPage { }
                              internal sealed class Hidden { }
                              [AppShellPage<Picker>(ExportTo = "OrderTargets")]
                              internal sealed class PickerPage : ContentPage { }
                              internal sealed class Picker { public Picker(PageContext<int, string> context) { } }
                              [AppShellOverlay<Editor>(ExportTo = "OrderTargets")]
                              internal sealed class EditorView : UserControl { }
                              internal sealed class Editor { public Editor(OverlayContext<int, bool> context) { } }
                              """;
        const string Consumer = """
                                using AppShell.Avalonia.Navigation.Registration;
                                using AppShell.Avalonia.Overlays.Registration;
                                using AppShellGenerated;

                                public class Consumer
                                {
                                    public ShellPageTarget<int> Order => OrderTargets.Order;
                                    public ShellPageTarget<int, string> Picker => OrderTargets.Picker;
                                    public ShellOverlayTarget<int, bool> Editor => OrderTargets.Editor;
                                }
                                """;
        var token = TestContext.Current.CancellationToken;
        var compilation = NavigationApiTests.CompileSource(Module).WithAssemblyName("OrderModule");
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics, token);

        diagnostics.Should().BeEmpty();
        using var moduleImage = new MemoryStream();
        var emit = output.Emit(moduleImage, cancellationToken: token);
        emit.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var consumer = NavigationApiTests.CompileSource(Consumer)
            .AddReferences(MetadataReference.CreateFromImage(moduleImage.ToArray()));
        consumer.GetDiagnostics(token).Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Should().BeEmpty();

        var catalog = output.GetTypeByMetadataName("AppShellGenerated.OrderTargets")!;
        catalog.GetMembers().OfType<IPropertySymbol>().Select(property => property.Name)
            .Should().BeEquivalentTo("Order", "Picker", "Editor");
        output.GetTypeByMetadataName("OrderPage")!.DeclaredAccessibility.Should().Be(Accessibility.Internal);
        var generated = driver.GetRunResult().GeneratedTrees.Select(tree => tree.GetText(token).ToString());
        generated.Should().Contain(source => source.Contains("AppShellPages.Order", StringComparison.Ordinal));
        generated.Should().Contain(source =>
            source.Contains(".WithRestoration(\"order.details\", 2)", StringComparison.Ordinal) &&
            source.Contains(".Create<global::Order>", StringComparison.Ordinal));
    }

    [Fact]
    public void CatalogNames_CanDifferOnlyByCase()
    {
        var compilation = NavigationApiTests.CompileSource("""
                                                           using AppShell.Avalonia.Navigation.Registration;
                                                           using Avalonia.Controls;
                                                           [AppShellPage<First>(ExportTo = "OrderTargets")]
                                                           internal sealed class FirstPage : ContentPage { }
                                                           internal sealed class First { }
                                                           [AppShellPage<Second>(ExportTo = "orderTargets")]
                                                           internal sealed class SecondPage : ContentPage { }
                                                           internal sealed class Second { }
                                                           """);
        var token = TestContext.Current.CancellationToken;
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics, token);

        diagnostics.Should().BeEmpty();
        output.GetTypeByMetadataName("AppShellGenerated.OrderTargets")!.GetMembers("First").Should().ContainSingle();
        output.GetTypeByMetadataName("AppShellGenerated.orderTargets")!.GetMembers("Second").Should().ContainSingle();
    }

    [Theory]
    [InlineData("OrderTargets", "PageContext<Hidden[]>")]
    [InlineData("OrderTargets", "PageContext<int, System.Collections.Generic.List<Hidden>>")]
    [InlineData("AppShellPages", "PageContext<int>")]
    [InlineData("Bad Name", "PageContext<int>")]
    public void InvalidExport_ReportsAtAttributeAndKeepsLocalAddress(string catalog, string context)
    {
        var compilation = NavigationApiTests.CompileSource($$"""
                                                             using AppShell.Avalonia.Navigation.Registration;
                                                             using AppShell.Avalonia.Navigation.Pages;
                                                             using Avalonia.Controls;

                                                             internal sealed class Hidden { }
                                                             internal sealed class Order { public Order({{context}} arg) { } }
                                                             [AppShellPage<Order>(ExportTo = "{{catalog}}")]
                                                             internal sealed class OrderPage : ContentPage { }
                                                             """);
        var token = TestContext.Current.CancellationToken;
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics, token);

        var diagnostic = diagnostics.Should().ContainSingle().Which;
        diagnostic.Id.Should().Be("ASHELL031");
        diagnostic.Location.SourceTree!.GetText(token).ToString(diagnostic.Location.SourceSpan)
            .Should().StartWith("AppShellPage<Order>");
        output.GetDiagnostics(token).Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        output.GetTypeByMetadataName("AppShellGenerated.AppShellPages")!.GetMembers("Order")
            .Should().ContainSingle();
    }
}
