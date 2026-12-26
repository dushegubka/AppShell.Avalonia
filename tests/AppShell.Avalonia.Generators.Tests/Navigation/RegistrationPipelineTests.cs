namespace AppShell.Avalonia.Generators.Tests.Navigation;

using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class RegistrationPipelineTests
{
    [Theory]
    [InlineData("AppShellPage", "PageContext<int>", "ContentPage", "view", true)]
    [InlineData("AppShellPage", "PageContext<int>", "ContentPage", "viewModel", true)]
    [InlineData("AppShellPage", "PageContext<int>", "ContentPage", "base", true)]
    [InlineData("AppShellOverlay", "OverlayContext<int, bool>", "UserControl", "view", true)]
    [InlineData("AppShellOverlay", "OverlayContext<int, bool>", "UserControl", "viewModel", true)]
    [InlineData("AppShellOverlay", "OverlayContext<int, bool>", "UserControl", "base", true)]
    [InlineData("AppShellView", "PageContext<int>", "UserControl", "view", true)]
    [InlineData("AppShellView", "PageContext<int>", "UserControl", "viewModel", true)]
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

                                                             {{(obsoleteType == "viewModel" ? obsolete : "")}}
                                                             internal sealed class TestViewModel { public TestViewModel({{context}} data) { } }
                                                             {{(obsoleteType == "base" ? obsolete : "")}}
                                                             internal class BaseView : {{baseType}} { }
                                                             {{(obsoleteType == "view" ? obsolete : "")}}
                                                             [{{marker}}<TestViewModel>]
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
                .Should().Be(marker + "<TestViewModel>");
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
                                                             public class TestViewModel { public TestViewModel({{context}} data) { } }
                                                             [{{marker}}<TestViewModel>, DeepLink("mail://items/{id:int}")]
                                                             public sealed class InvalidView : {{view}}
                                                             {
                                                                 public InvalidView() { }
                                                                 public InvalidView(TestViewModel viewModel) { }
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

    [Theory]
    [InlineData("typeof(Marker)", true)]
    [InlineData("typeof(Marker[])", true)]
    [InlineData("Choice.First", true)]
    [InlineData("typeof(Accessible)", false)]
    public void KeyedService_RequiresAKeyAccessibleToTheGeneratedFactory(string key, bool invalid)
    {
        var compilation = NavigationApiTests.CompileSource($$"""
                                                             using System;
                                                             using AppShell.Avalonia.Navigation.Registration;
                                                             using Microsoft.Extensions.DependencyInjection;
                                                             internal sealed class Model { }
                                                             [AppShellPage<Model>]
                                                             internal sealed class View : Avalonia.Controls.ContentPage
                                                             {
                                                                 private sealed class Marker { }
                                                                 private enum Choice { First }
                                                                 internal sealed class Accessible { }
                                                                 public View([FromKeyedServices({{key}})] IServiceProvider service) { }
                                                             }
                                                             """);
        var token = TestContext.Current.CancellationToken;
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics, token);

        if (invalid)
        {
            var diagnostic = diagnostics.Should().ContainSingle().Which;
            diagnostic.Id.Should().Be("ASHELL003");
            diagnostic.Location.IsInSource.Should().BeTrue();
        }
        else
        {
            diagnostics.Should().BeEmpty();
        }

        output.GetDiagnostics(token).Should().NotContain(item => item.Severity == DiagnosticSeverity.Error);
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
                                                           public class TestViewModel { public TestViewModel(PageContext<int> data) { } }
                                                           [AppShellPage<TestViewModel>, DeepLink("mail://items/{id:int}")]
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
