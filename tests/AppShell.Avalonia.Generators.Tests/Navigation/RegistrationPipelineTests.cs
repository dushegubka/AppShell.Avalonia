namespace AppShell.Avalonia.Generators.Tests.Navigation;

using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class RegistrationPipelineTests
{
    [Theory]
    [InlineData("AppShellPage", "PageContext<int>", "ContentPage", "view", true)]
    [InlineData("AppShellPage", "PageContext<int>", "ContentPage", "model", true)]
    [InlineData("AppShellPage", "PageContext<int>", "ContentPage", "base", true)]
    [InlineData("AppShellOverlay", "OverlayContext<int, bool>", "UserControl", "view", true)]
    [InlineData("AppShellOverlay", "OverlayContext<int, bool>", "UserControl", "model", true)]
    [InlineData("AppShellOverlay", "OverlayContext<int, bool>", "UserControl", "base", true)]
    [InlineData("AppShellView", "PageContext<int>", "UserControl", "view", true)]
    [InlineData("AppShellView", "PageContext<int>", "UserControl", "model", true)]
    [InlineData("AppShellView", "PageContext<int>", "UserControl", "base", true)]
    [InlineData("AppShellPage", "PageContext<int>", "ContentPage", "view", false)]
    [InlineData("AppShellOverlay", "OverlayContext<int, bool>", "UserControl", "view", false)]
    [InlineData("AppShellView", "PageContext<int>", "UserControl", "view", false)]
    public void ObsoleteType_ReportsOneDiagnosticAtTheRegistrationAttribute(string marker, string context,
        string baseType, string obsoleteType, bool isError)
    {
        var obsolete = $"[System.Obsolete(\"Old type\", {isError.ToString().ToLowerInvariant()})]";
        var compilation = NavigationApiTests.CompileSource($$"""
                                                             using AppShell.Avalonia.Navigation.Registration;
                                                             using AppShell.Avalonia.Overlays.Registration;
                                                             using AppShell.Avalonia.Navigation.Pages;
                                                             using AppShell.Avalonia.Overlays.Results;
                                                             using Avalonia.Controls;

                                                             {{(obsoleteType == "model" ? obsolete : "")}}
                                                             internal sealed class Model { public Model({{context}} data) { } }
                                                             {{(obsoleteType == "base" ? obsolete : "")}}
                                                             internal class BaseView : {{baseType}} { }
                                                             {{(obsoleteType == "view" ? obsolete : "")}}
                                                             [{{marker}}<Model>]
                                                             internal sealed class OldView : BaseView { }
                                                             """);
        var token = TestContext.Current.CancellationToken;
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics, token);

        output.GetDiagnostics(token).Where(d => d.Severity == DiagnosticSeverity.Error &&
                                                d.Location.SourceTree != compilation.SyntaxTrees.Single())
            .Should().BeEmpty();
        var generated = driver.GetRunResult().GeneratedTrees.Select(tree => tree.GetText(token).ToString());
        if (isError)
        {
            var diagnostic = diagnostics.Should().ContainSingle().Which;
            diagnostic.Id.Should().Be("ASHELL030");
            diagnostic.Location.SourceTree.Should().BeSameAs(compilation.SyntaxTrees.Single());
            diagnostic.Location.SourceTree!.GetText(token).ToString(diagnostic.Location.SourceSpan)
                .Should().Be(marker + "<Model>");
            generated.Should().NotContain(source => source.Contains("global::OldView", StringComparison.Ordinal));
        }
        else
        {
            diagnostics.Should().BeEmpty();
            generated.Should().Contain(source => source.Contains("global::OldView", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData("AppShellPage", "PageContext<int>", "ContentPage")]
    [InlineData("AppShellOverlay", "OverlayContext<int, bool>", "UserControl")]
    public void InvalidConstructor_WithLink_ReportsOnlyTheDeclaration(string marker, string context, string view)
    {
        // Arrange
        var compilation = NavigationApiTests.CompileSource($$"""
                                                             using AppShell.Avalonia.Navigation.Registration;
                                                             using AppShell.Avalonia.Overlays.Registration;
                                                             using AppShell.Avalonia.Navigation.Pages;
                                                             using AppShell.Avalonia.Overlays.Results;
                                                             using AppShell.Avalonia.Navigation.DeepLinks;
                                                             using Avalonia.Controls;
                                                             public class Model { public Model({{context}} data) { } }
                                                             [{{marker}}<Model>, DeepLink("mail://items/{id:int}")]
                                                             public sealed class InvalidView : {{view}}
                                                             {
                                                                 public InvalidView() { }
                                                                 public InvalidView(Model model) { }
                                                             }
                                                             """);
        var token = TestContext.Current.CancellationToken;
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        // Act
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var diagnostics, token);

        // Assert
        diagnostics.Should().ContainSingle().Which.Id.Should().Be("ASHELL003");
        updated.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
    }

    [Fact]
    public void UnrelatedEdit_DoesNotRegenerateRegistrationsOrLinks()
    {
        // Arrange
        var compilation = NavigationApiTests.CompileSource("""
                                                           using AppShell.Avalonia.Navigation.Registration;
                                                           using AppShell.Avalonia.Overlays.Registration;
                                                           using AppShell.Avalonia.Navigation.Pages;
                                                           using AppShell.Avalonia.Overlays.Results;
                                                           using AppShell.Avalonia.Navigation.DeepLinks;
                                                           using Avalonia.Controls;
                                                           public class Model { public Model(PageContext<int> data) { } }
                                                           [AppShellPage<Model>, DeepLink("mail://items/{id:int}")]
                                                           public sealed class ItemPage : ContentPage { }
                                                           public class Picker { public Picker(OverlayContext<int, bool> data) { } }
                                                           [AppShellOverlay<Picker>, DeepLink("mail://select/{id:int}")]
                                                           public sealed class PickerView : UserControl { }
                                                           """);
        var token = TestContext.Current.CancellationToken;
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new AppShellPageGenerator().AsSourceGenerator()],
            driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));
        driver = driver.RunGenerators(compilation, token);

        // Act
        var changed =
            compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("class Unrelated { }", cancellationToken: token));
        driver = driver.RunGenerators(changed, token);
        var result = driver.GetRunResult().Results.Single();

        // Assert
        result.Diagnostics.Should().BeEmpty();
        result.GeneratedSources.Should().HaveCount(4);
        result.TrackedOutputSteps.Values.SelectMany(steps => steps).SelectMany(step => step.Outputs)
            .Should().OnlyContain(output => output.Reason == IncrementalStepRunReason.Cached);
    }
}
