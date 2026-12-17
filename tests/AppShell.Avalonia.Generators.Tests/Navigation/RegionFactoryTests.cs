namespace AppShell.Avalonia.Generators.Tests.Navigation;

using global::AppShell.Avalonia.Navigation.Pages;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class RegionFactoryTests
{
    private static readonly MetadataReference[] _references =
    [
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(IServiceProvider).Assembly.Location),
        MetadataReference.CreateFromFile(System.Reflection.Assembly.Load("System.Runtime").Location),
        MetadataReference.CreateFromFile(typeof(global::Avalonia.Controls.ContentPage).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(global::Avalonia.AvaloniaObject).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(Microsoft.Extensions.DependencyInjection.IServiceCollection).Assembly
            .Location),
        MetadataReference.CreateFromFile(typeof(PageContext<>).Assembly.Location)
    ];

    [Theory]
    [InlineData("", "", "", true)]
    [InlineData("", "[System.Obsolete(\"DI only\", true)]", "", false)]
    [InlineData(", System.IServiceProvider service", "", "", false)]
    [InlineData("", "public required string Name;", "", false)]
    [InlineData("", "", "public required string Name { get; set; }", false)]
    public void Generate_TypedPage_EmitsDirectFactoryOnlyWhenSafe(string viewDependency, string member,
        string inheritedMember, bool direct)
    {
        // Arrange
        var source = $$"""
                       using AppShell.Avalonia.Navigation.Registration;
                       using AppShell.Avalonia.Navigation.Contracts;
                       using AppShell.Avalonia.Navigation.Pages;
                       using AppShell.Avalonia.Navigation.Regions;
                       internal class BaseModel { {{inheritedMember}} }
                       internal sealed class Model : BaseModel
                       {
                           {{member}}
                           public Model(INavigator navigation, PageContext<int> input) { }
                       }
                       [AppShellPage<Model>]
                       internal sealed class InboxPage : Avalonia.Controls.ContentPage
                       {
                           public InboxPage(Model model{{viewDependency}}) { }
                       }
                       """;
        var token = TestContext.Current.CancellationToken;
        var tree = CSharpSyntaxTree.ParseText(source, cancellationToken: token);
        var compilation = CSharpCompilation.Create("Regions", [tree], _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        // Act
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var errors, token);

        // Assert
        errors.Should().BeEmpty();
        updated.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var pages = driver.GetRunResult().GeneratedTrees.Single(item =>
            item.FilePath.EndsWith("AppShellPages.g.cs", StringComparison.Ordinal)).ToString();
        pages.Contains("new global::Model(navigation, data)", StringComparison.Ordinal).Should().Be(direct);
        pages.Should().Contain("MapWithPageScope");
    }

    [Theory]
    [InlineData("public required string ExternalId { get; init; }", "", "", false)]
    [InlineData("", "public required string ExternalId;", "", false)]
    [InlineData("", "", "[System.Obsolete(\"Old\", true)]", false)]
    [InlineData("", "", "[System.Obsolete(\"Old\")]", true)]
    [InlineData("", "public required string ExternalId;", "[System.Diagnostics.CodeAnalysis.SetsRequiredMembers]",
        true)]
    public void Generate_ViewConstructor_ReportsInvalidFactoryAtSource(string member, string inherited,
        string attribute,
        bool supported)
    {
        // Arrange
        var source = $$"""
                       using AppShell.Avalonia.Navigation.Registration;
                       internal sealed class Model { }
                       internal class BasePage : Avalonia.Controls.ContentPage { {{inherited}} }
                       [AppShellPage<Model>]
                       internal sealed class InboxPage : BasePage
                       {
                           {{member}}
                           {{attribute}}
                           public InboxPage(Model model) { }
                       }
                       """;
        var token = TestContext.Current.CancellationToken;
        var tree = CSharpSyntaxTree.ParseText(source, cancellationToken: token);
        var compilation = CSharpCompilation.Create("Documents", [tree], _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        // Act
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var diagnostics, token);

        // Assert
        if (supported)
        {
            diagnostics.Should().BeEmpty();
        }
        else
        {
            var diagnostic = diagnostics.Should().ContainSingle().Which;
            diagnostic.Id.Should().Be("ASHELL003");
            diagnostic.Location.SourceTree.Should().BeSameAs(tree);
        }

        updated.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
    }

    [Theory]
    [InlineData("IBackNavigator")]
    [InlineData("IPageNavigator")]
    [InlineData("IPageResultNavigator")]
    public void Generate_NarrowNavigationDependency_WorksWithoutContainer(string contract)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var source = $$"""
                       using AppShell.Avalonia.Navigation.Registration;
                       using AppShell.Avalonia.Navigation.Contracts;
                       internal sealed class Model
                       {
                           public Model({{contract}} navigation) { }
                       }
                       [AppShellPage<Model>]
                       internal sealed class InboxPage : Avalonia.Controls.ContentPage
                       {
                           public InboxPage(Model model) { }
                       }
                       """;
        var tree = CSharpSyntaxTree.ParseText(source, cancellationToken: token);
        var compilation = CSharpCompilation.Create("Documents", [tree], _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        // Act
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var diagnostics, token);

        // Assert
        diagnostics.Should().BeEmpty();
        updated.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var pages = driver.GetRunResult().GeneratedTrees.Single(item =>
            item.FilePath.EndsWith("AppShellPages.g.cs", StringComparison.Ordinal));
        pages.ToString().Should().Contain("new global::Model(navigation)");
    }
}
