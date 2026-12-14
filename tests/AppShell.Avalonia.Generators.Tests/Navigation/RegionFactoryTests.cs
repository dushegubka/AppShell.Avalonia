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
}
