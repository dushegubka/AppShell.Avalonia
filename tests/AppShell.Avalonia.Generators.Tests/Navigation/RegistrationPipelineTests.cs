namespace AppShell.Avalonia.Generators.Tests.Navigation;

using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class RegistrationPipelineTests
{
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
