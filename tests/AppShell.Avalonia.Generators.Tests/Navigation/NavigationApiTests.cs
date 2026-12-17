namespace AppShell.Avalonia.Generators.Tests.Navigation;

using global::AppShell.Avalonia.Navigation.Pages;
using AwesomeAssertions;
using global::AppShell.Avalonia.Generators.Navigation;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.CSharp;

public sealed class NavigationApiTests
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
    [InlineData("n.PushAsync(target)", false)]
    [InlineData("n.ReplaceStackAsync(target)", false)]
    [InlineData("n.PushAsync(target, token)", false)]
    [InlineData("n.PushAsync(target, 42)", true)]
    [InlineData("n.PushViewModelAsync(model, title: \"draft\")", true)]
    [InlineData("n.ReplaceAsync(target, 42)", true)]
    [InlineData("n.PushAsync(picker, 7)", true)]
    [InlineData("n.PushForResultAsync(picker, 7)", true)]
    public void Navigator_OnlyValidCallsBind(string expression, bool valid)
    {
        // Arrange
        var compilation = Compile(expression);

        // Act
        var errors = compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(item => item.Severity == DiagnosticSeverity.Error).ToArray();

        // Assert
        if (valid)
        {
            errors.Should().BeEmpty();
        }
        else
        {
            errors.Should().Contain(d => d.Id == "CS1501" || d.Id == "CS1503" || d.Id == "CS0411");
        }
    }

    [Theory]
    [InlineData(
        "n.ReplaceAsync(target, 42, PageOptions.JoinDuplicates(42) with { Reuse = ShellPageReuse.ReuseCurrent })",
        "ASHELL021")]
    [InlineData(
        "n.ReplaceAsync(target, 42, new PageOptions { Key = new ShellPageKey(1), Reuse = ShellPageReuse.ReuseCurrent } with { ActivateRegion = false })",
        "ASHELL021")]
    [InlineData(
        "n.ReplaceAsync(target, 42, PageOptions.ReuseExisting(1) with { ActivateRegion = false } with { Group = null })",
        "ASHELL021")]
    [InlineData("n.ReplaceAsync(target, 42, options with { Reuse = ShellPageReuse.ReuseCurrent })", "ASHELL021")]
    [InlineData("n.PushAsync(target, 42, options with { Reuse = ShellPageReuse.ReuseCurrent })", null)]
    [InlineData("n.ReplaceAsync(target, 42, PageOptions.ReuseExisting(42) with { ActivateRegion = false })",
        "ASHELL021")]
    [InlineData("n.ReplaceAsync(target, 42, PageOptions.ReuseExisting(42) with { Reuse = ShellPageReuse.AlwaysPush })",
        null)]
    [InlineData("n.ReplaceAsync(target, 42, PageOptions.ReuseExisting(42))", "ASHELL021")]
    [InlineData("n.ReplaceStackAsync(target, 42, PageOptions.ReuseExisting(42))", "ASHELL021")]
    [InlineData("n.ReplaceAsync(new ShellPageRequest(model) { Options = PageOptions.ReuseExisting(42) })", "ASHELL021")]
    [InlineData("pages.ReplaceStackAsync(new ShellPageRequest(model) { Options = PageOptions.ReuseExisting(42) })",
        "ASHELL021")]
    [InlineData(
        "n.ReplaceAsync(target, 42, new PageOptions { Key = new ShellPageKey(42), Reuse = ShellPageReuse.ReuseCurrent })",
        "ASHELL021")]
    [InlineData("n.ReplaceAsync(target, 42, PageOptions.JoinDuplicates(42))", null)]
    [InlineData("n.PushAsync(target, 42, PageOptions.ReuseExisting(42))", null)]
    [InlineData("n.PushAsync(target, 1, new PageOptions { DuplicatePolicy = ShellPageDuplicatePolicy.Join })",
        "ASHELL018")]
    [InlineData("n.PushAsync(target, 1, new PageOptions { Reuse = ShellPageReuse.ReuseCurrent })", "ASHELL018")]
    [InlineData("n.PushForResultAsync(picker, 1, PageOptions.ReuseExisting(1))", "ASHELL019")]
    [InlineData(
        "n.PushAsync(target, 1, new PageOptions { Section = new AppShell.Avalonia.Navigation.Sections.ShellSectionId(\"main\") })",
        "ASHELL020")]
    [InlineData("n.PushAsync(target, 1, PageOptions.JoinDuplicates(1))", null)]
    [InlineData(
        "n.PushAsync(target, 1, new PageOptions { Key = new ShellPageKey(1), DuplicatePolicy = ShellPageDuplicatePolicy.Join })",
        null)]
    public async Task Options_KnownInvalidCombination_IsReportedAtCallSite(string expression, string? expected)
    {
        // Arrange
        var compilation = Compile(expression);
        var token = TestContext.Current.CancellationToken;
        compilation.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        // Act
        var diagnostics =
            await compilation.WithAnalyzers([new PageOptionsAnalyzer()]).GetAnalyzerDiagnosticsAsync(token);

        // Assert
        if (expected is null)
        {
            diagnostics.Should().BeEmpty();
        }
        else
        {
            diagnostics.Should().ContainSingle(d => d.Id == expected && d.Location.IsInSource);
        }
    }

    [Fact]
    public void Navigator_ExplicitImplementationsRemainValid()
    {
        // Arrange
        const string Source = """
                              using AppShell.Avalonia.Navigation.Contracts;
                              using AppShell.Avalonia.Navigation.Pages;
                              using System.Threading;
                              using System.Threading.Tasks;

                              interface ICustomNavigator : INavigator
                              {
                                  bool INavigator.CanGoBack => false;
                                  Task<NavigationResult> INavigator.GoBackAsync(CancellationToken token) => throw null;
                                  Task<NavigationResult> INavigator.PushAsync(ShellPageRequest page, CancellationToken token) => throw null;
                                  Task<NavigationResult> INavigator.ReplaceAsync(ShellPageRequest page, CancellationToken token) => throw null;
                                  Task<NavigationResult> INavigator.ReplaceStackAsync(ShellPageRequest page, CancellationToken token) => throw null;
                              }
                              """;

        // Act
        var diagnostics = CompileSource(Source).GetDiagnostics(TestContext.Current.CancellationToken);

        // Assert
        diagnostics.Where(item => item.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
    }

    private static CSharpCompilation Compile(string expression)
    {
        var source = $$"""
                       using AppShell.Avalonia.Navigation.Registration;
                       using AppShell.Avalonia.Navigation.Contracts;
                       using AppShell.Avalonia.Navigation.Pages;
                       using AppShell.Avalonia.Navigation.Regions;
                       using System.Threading;
                       class Caller
                       {
                           void Open(NavigationRegion n, IPageNavigator pages, ShellPageTarget<int> target,
                               ShellPageTarget<int, string> picker, object model, PageOptions options, CancellationToken token)
                           {
                               {{expression}};
                           }
                       }
                       """;
        return CompileSource(source);
    }

    private static CSharpCompilation CompileSource(string source)
    {
        var syntax = CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken);
        return CSharpCompilation.Create("UserApp", [syntax], _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }
}
