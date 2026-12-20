namespace AppShell.Avalonia.Generators.Tests.Navigation;

using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class ViewTemplateTests
{
    [Fact]
    public void Mappings_BuildWithoutReflectionOrServiceRegistration()
    {
        // Arrange
        var compilation = NavigationApiTests.CompileSource("""
                                                           using AppShell.Avalonia.Navigation.Registration;
                                                           using Avalonia.Controls;
                                                           using Avalonia.Controls.Templates;
                                                           public class Card { }
                                                           public class Composer { }
                                                           [AppShellView<Card>]
                                                           public sealed class CardView : UserControl { }
                                                           [AppShellView<Composer>]
                                                           public sealed class ComposerView : UserControl
                                                           {
                                                               public ComposerView(Composer model) { DataContext = model; }
                                                           }
                                                           public static class UseIt
                                                           {
                                                               public static IDataTemplate Create() => new AppShellGenerated.AppShellViews();
                                                           }
                                                           """);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());
        var token = TestContext.Current.CancellationToken;

        // Act
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var issues, token);

        // Assert
        issues.Should().BeEmpty();
        output.GetDiagnostics(token).Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var template = driver.GetRunResult().GeneratedTrees
            .Single(t => t.FilePath.EndsWith("AppShellViews.g.cs", StringComparison.Ordinal));
        var code = template.GetText(token).ToString();
        code.Should().Contain("new global::ComposerView(model)").And.Contain("new global::CardView()")
            .And.Contain("DataContext = model").And.NotContain("IServiceProvider").And.NotContain("Activator.");
    }

    [Fact]
    public void Constructors_IgnoreServiceOverloadsAndPreferTheExactModel()
    {
        // Arrange
        var compilation = NavigationApiTests.CompileSource("""
                                                           using AppShell.Avalonia.Navigation.Registration;
                                                           using Avalonia.Controls;
                                                           public class Card { }
                                                           public class Editor { }
                                                           [AppShellView<Card>]
                                                           public sealed class CardView : UserControl
                                                           {
                                                               public CardView() { }
                                                               public CardView(string text) { }
                                                           }
                                                           [AppShellView<Editor>]
                                                           public sealed class EditorView : UserControl
                                                           {
                                                               public EditorView() { }
                                                               public EditorView(Editor editor) { DataContext = editor; }
                                                           }
                                                           """);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());
        var token = TestContext.Current.CancellationToken;

        // Act
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var issues, token);

        // Assert
        issues.Should().BeEmpty();
        output.GetDiagnostics(token).Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var tree = driver.GetRunResult().GeneratedTrees
            .Single(t => t.FilePath.EndsWith("AppShellViews.g.cs", StringComparison.Ordinal));
        tree.GetText(token).ToString().Should().Contain("new global::EditorView(model)").And
            .Contain("new global::CardView()");
    }

    [Theory]
    [InlineData("[AppShellView<Item>] class PageA : UserControl { public PageA(string name) { } }", "ASHELL026")]
    [InlineData("[AppShellView<Item>] class PageA { }", "ASHELL026")]
    [InlineData("[AppShellView<Item>] class A : UserControl { } [AppShellView<Item>] class B : UserControl { }",
        "ASHELL027")]
    public void InvalidMapping_ReportsTheOffendingAttribute(string declarations, string id)
    {
        // Arrange
        var compilation = NavigationApiTests.CompileSource($$"""
                                                             using AppShell.Avalonia.Navigation.Registration;
                                                             using Avalonia.Controls;
                                                             public sealed class Item { }
                                                             {{declarations}}
                                                             """);
        var token = TestContext.Current.CancellationToken;
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        // Act
        driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics, token);

        // Assert
        diagnostics.Should().NotBeEmpty().And.OnlyContain(d => d.Id == id && d.Location.IsInSource);
    }
}
