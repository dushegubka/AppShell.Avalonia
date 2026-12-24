namespace AppShell.Avalonia.Generators.Tests.Navigation;

using global::AppShell.Avalonia.Navigation.Pages;
using AwesomeAssertions;
using global::AppShell.Avalonia.Generators.Navigation;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

public sealed class NavigationApiTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData("namespace Example;", "")]
    [InlineData("", "namespace Example;")]
    public void ShellAlias_ResolvesBeforeAndAfterFileScopedNamespace(string before, string after)
    {
        // Arrange
        var source = $$"""
                       {{before}}
                       using Shell = global::AppShell.Avalonia.Controls.AppShell;
                       {{after}}
                       public class Main
                       {
                           public Shell Root { get; } = new Shell();
                       }
                       """;

        // Act
        var diagnostics = CompileSource(source).GetDiagnostics(TestContext.Current.CancellationToken);

        // Assert
        diagnostics.Should().NotContain(item => item.Severity == DiagnosticSeverity.Error);
    }

    private static readonly MetadataReference[] _references =
    [
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(System.Reflection.Assembly.Load("System.ObjectModel").Location),
        MetadataReference.CreateFromFile(typeof(IServiceProvider).Assembly.Location),
        MetadataReference.CreateFromFile(System.Reflection.Assembly.Load("System.Runtime").Location),
        MetadataReference.CreateFromFile(typeof(global::Avalonia.Controls.ContentPage).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(global::Avalonia.AvaloniaObject).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(Microsoft.Extensions.DependencyInjection.IServiceCollection).Assembly
            .Location),
        MetadataReference.CreateFromFile(typeof(PageContext<>).Assembly.Location)
    ];

    [Theory]
    [InlineData("pages.PushAsync(target, 42)", true)]
    [InlineData("pages.PushAsync<global::Avalonia.Controls.ContentPage>(token)", true)]
    [InlineData("pages.PushAsync<global::Avalonia.Controls.ContentPage>(options, token)", true)]
    [InlineData("pages.PushViewModelAsync<object>(options, token)", true)]
    [InlineData("pages.PushViewModelAsync<object>(token)", true)]
    [InlineData("pages.PushViewModelAsync(viewModel, token)", true)]
    [InlineData("pages.PushViewModelAsync(viewModel, title: \"draft\")", true)]
    [InlineData("pages.PushAsync(plain, token)", true)]
    [InlineData("pages.PushAsync(target, 42, token)", true)]
    [InlineData("pages.ReplaceAsync(plain, token)", true)]
    [InlineData("pages.ReplaceAsync(target, 42, token)", true)]
    [InlineData("pages.ReplaceStackAsync(plain, token)", true)]
    [InlineData("pages.ReplaceStackAsync(target, 42, token)", true)]
    [InlineData("results.PushAsync(picker, 7, token)", true)]
    [InlineData("results.PushForResultAsync(picker, 7, token)", true)]
    [InlineData("nav.PushForResultAsync(picker, 7, token)", true)]
    [InlineData("n.PushAsync(picker, 7, token)", true)]
    [InlineData("nav.PushAsync(target, 42, null)", true)]
    [InlineData("n.PushForResultAsync(picker, 7, openingCancellationToken: token)", true)]
    [InlineData("nav.PushForResultAsync(picker, 7, options, token)", true)]
    [InlineData("nav.PushForResultAsync(picker, token)", false)]
    [InlineData("n.PushForResultAsync(picker, \"wrong\", token)", false)]
    [InlineData("nav.ReplaceAsync(target, \"wrong\", token)", false)]
    [InlineData("pages.ReplaceAsync(target, 42, options, token)", true)]
    [InlineData("pages.ReplaceStackAsync(target, 42, cancellationToken: token)", true)]
    [InlineData("pages.PushAsync(target)", false)]
    [InlineData("pages.PushAsync(target, \"42\")", false)]
    [InlineData("nav.PushAsync(target, 42)", true)]
    [InlineData("nav.PushAsync(picker, 7)", true)]
    [InlineData("nav.PushForResultAsync(picker, 7)", true)]
    [InlineData("nav.GoBackAsync(token)", true)]
    [InlineData("_ = nav.CanGoBack", true)]
    [InlineData("n.PushAsync(target)", false)]
    [InlineData("n.ReplaceStackAsync(target)", false)]
    [InlineData("n.PushAsync(target, token)", false)]
    [InlineData("n.PushAsync(target, 42)", true)]
    [InlineData("n.PushViewModelAsync(viewModel, title: \"draft\")", true)]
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
    [InlineData(
        "PageNavigationExtensions.PushAsync(target: target, input: 42, options: new PageOptions { Section = new AppShell.Avalonia.Navigation.Sections.ShellSectionId(\"main\") }, nav: n)",
        "ASHELL020")]
    [InlineData("pages.ReplaceStackAsync(target, 42, PageOptions.ReuseExisting(42))", "ASHELL021")]
    [InlineData("pages.ReplaceAsync(target, 42, PageOptions.ReuseExisting(42))", "ASHELL021")]
    [InlineData("pages.PushAsync(target, 42, new PageOptions { DuplicatePolicy = ShellPageDuplicatePolicy.Join })",
        "ASHELL018")]
    [InlineData("nav.PushForResultAsync(picker, 7, PageOptions.ReuseExisting(42))", "ASHELL019")]
    [InlineData("results.PushForResultAsync(picker, 7, PageOptions.ReuseExisting(42))", "ASHELL019")]
    [InlineData(
        "pages.PushAsync(target, 42, new PageOptions { Section = new AppShell.Avalonia.Navigation.Sections.ShellSectionId(\"main\") })",
        null)]
    [InlineData("nav.ReplaceAsync(target, 42, PageOptions.ReuseExisting(42))", "ASHELL021")]
    [InlineData("n.ReplaceAsync(target, 42, options with { Reuse = ShellPageReuse.ReuseCurrent })", "ASHELL021")]
    [InlineData("n.PushAsync(target, 42, options with { Reuse = ShellPageReuse.ReuseCurrent })", null)]
    [InlineData("n.ReplaceAsync(target, 42, PageOptions.ReuseExisting(42) with { ActivateRegion = false })",
        "ASHELL021")]
    [InlineData("n.ReplaceAsync(target, 42, PageOptions.ReuseExisting(42) with { Reuse = ShellPageReuse.AlwaysPush })",
        null)]
    [InlineData("n.ReplaceAsync(target, 42, PageOptions.ReuseExisting(42))", "ASHELL021")]
    [InlineData("n.ReplaceStackAsync(target, 42, PageOptions.ReuseExisting(42))", "ASHELL021")]
    [InlineData("n.ReplaceAsync(new ShellPageRequest(viewModel) { Options = PageOptions.ReuseExisting(42) })", "ASHELL021")]
    [InlineData("pages.ReplaceStackAsync(new ShellPageRequest(viewModel) { Options = PageOptions.ReuseExisting(42) })",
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
    [InlineData("n.PushAsync(target, 1, new PageOptions { Section = null })", null)]
    [InlineData("n.PushAsync(target, 1, new PageOptions { Section = default })", null)]
    [InlineData("ShellSectionId? optional = null; n.PushAsync(target, 1, new PageOptions { Section = optional })",
        null)]
    [InlineData("ShellSectionId id = new(\"main\"); n.PushAsync(target, 1, new PageOptions { Section = id })",
        "ASHELL020")]
    [InlineData(
        "n.PushAsync(target, 1, new PageOptions { Section = new ShellSectionId(\"main\") } with { Section = options.Section })",
        null)]
    [InlineData("n.PushAsync(target, 1, PageOptions.JoinDuplicates(1))", null)]
    [InlineData("pages.PushAsync(target, 1, PageOptions.JoinDuplicates(1) with { Key = null })", "ASHELL018")]
    [InlineData("pages.PushViewModelAsync<object>(new PageOptions { Reuse = ShellPageReuse.ReuseCurrent })",
        "ASHELL018")]
    [InlineData(
        "pages.PushAsync(new ShellPageRequest(new ShellPageContent(viewModel, Lifetime: new Resource())) { Options = PageOptions.JoinDuplicates(1) })",
        "ASHELL044")]
    [InlineData(
        "nav.PushAsync(new ShellPageRequest(new ShellPageContent(viewModel, null, new Resource())) { Options = PageOptions.ReuseExisting(1) })",
        "ASHELL044")]
    [InlineData(
        "n.PushAsync(new ShellPageRequest(new ShellPageContent(viewModel, Lifetime: new Resource())) { Options = new PageOptions { Key = new ShellPageKey(1), DuplicatePolicy = ShellPageDuplicatePolicy.Join } })",
        "ASHELL044")]
    [InlineData(
        "n.PushAsync(new ShellPageRequest(new ShellPageContent(viewModel, Lifetime: null)) { Options = PageOptions.JoinDuplicates(1) })",
        null)]
    [InlineData(
        "n.PushAsync(new ShellPageRequest(new ShellPageContent(viewModel, Lifetime: new Resource())) { Options = PageOptions.JoinDuplicates(1) with { DuplicatePolicy = ShellPageDuplicatePolicy.Ignore } })",
        null)]
    [InlineData(
        "n.PushAsync(new ShellPageRequest(_ => System.Threading.Tasks.ValueTask.FromResult(new ShellPageContent(viewModel, Lifetime: new Resource()))) { Options = PageOptions.ReuseExisting(1) })",
        null)]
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
    public void Navigator_ExplicitImplementationsUseOnlyThreePageOperations()
    {
        // Arrange
        const string Source = """
                              using AppShell.Avalonia.Navigation.Contracts;
                              using AppShell.Avalonia.Navigation.Pages;
                              using AppShell.Avalonia.Navigation.Registration;
                              using System.Threading;
                              using System.Threading.Tasks;

                              sealed class Fake : IPageNavigator, IBackNavigator
                              {
                                  bool IBackNavigator.CanGoBack => false;

                                  Task<NavigationResult> IBackNavigator.GoBackAsync(CancellationToken token) =>
                                      Task.FromResult(NavigationResult.NoHistory);

                                  Task<NavigationResult> IPageNavigator.NavigateAsync(
                                      PageOperation operation, ShellPageRequest page, CancellationToken token) =>
                                      Task.FromResult(NavigationResult.Completed);

                                  Task<NavigationResult> IPageNavigator.NavigateAsync(
                                      PageOperation operation, ShellPageTarget target, PageOptions options,
                                      CancellationToken token) => Task.FromResult(NavigationResult.Completed);

                                  Task<NavigationResult> IPageNavigator.NavigateAsync<T>(
                                      PageOperation operation, ShellPageTarget<T> target, T input,
                                      PageOptions options, CancellationToken token) => Task.FromResult(NavigationResult.Completed);
                              }
                              """;

        // Act
        var diagnostics = CompileSource(Source).GetDiagnostics(TestContext.Current.CancellationToken);

        // Assert
        diagnostics.Where(item => item.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
    }

    [Theory]
    [InlineData("pages.NavigateAsync(PageOperation.Push, target, 42)")]
    [InlineData("nav.NavigateAsync(PageOperation.Replace, target, 42)")]
    [InlineData("n.NavigateAsync(PageOperation.ReplaceStack, target, 42)")]
    [InlineData("_ = nav.Overlays")]
    public void Consumer_CannotCallImplementationMembers(string expression)
    {
        // Arrange
        var compilation = Compile(expression);

        // Act
        var errors = compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(item => item.Severity == DiagnosticSeverity.Error);

        // Assert
        errors.Should().Contain(item => item.Id == "CS0122" || item.Id == "CS1061");
    }

    [Fact]
    public void GeneratedRegistration_PageCallsDoNotRequireNewImports()
    {
        // Arrange
        const string Source = """
                              using AppShell.Avalonia.Navigation.Pages;
                              using AppShell.Avalonia.Navigation.Session;
                              using AppShell.Avalonia.Navigation.Regions;

                              internal static class Consumer
                              {
                                  public static void Open(AppShellSession session, NavigationRegion region, ShellPageRequest page)
                                  {
                                      _ = session.Navigation.PushAsync(page);
                                      _ = region.ReplaceAsync(page);
                                      _ = region.ReplaceStackAsync(page);
                                  }
                              }
                              """;
        var token = TestContext.Current.CancellationToken;
        var compilation = CompileSource(Source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        // Act
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var diagnostics, token);

        // Assert
        diagnostics.Should().BeEmpty();
        updated.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
    }

    [Theory]
    [InlineData("pages.PushAsync(plain, default)")]
    [InlineData("pages.PushAsync<global::Avalonia.Controls.ContentPage>(default)")]
    [InlineData("pages.PushViewModelAsync<object>(default)")]
    [InlineData("pages.PushViewModelAsync(viewModel, default)")]
    [InlineData("nav.PushAsync(target, 42, default)")]
    [InlineData("n.ReplaceAsync(plain, default)")]
    [InlineData("pages.ReplaceAsync(target, 42, default)")]
    [InlineData("nav.ReplaceStackAsync(plain, default)")]
    [InlineData("n.ReplaceStackAsync(target, 42, default)")]
    [InlineData("results.PushAsync(picker, 7, default)")]
    [InlineData("nav.PushForResultAsync(picker, 7, default)")]
    [InlineData("n.PushForResultAsync(picker, 7, default)")]
    public void PositionalDefault_StillBindsToPageOptions(string expression)
    {
        // Arrange
        var compilation = Compile(expression);
        var token = TestContext.Current.CancellationToken;
        var tree = compilation.SyntaxTrees.Single();
        var call = tree.GetRoot(token).DescendantNodes().OfType<InvocationExpressionSyntax>().Single();

        // Act
        var operation = compilation.GetSemanticModel(tree).GetOperation(call, token);

        // Assert
        var invocation = operation.Should().BeAssignableTo<IInvocationOperation>().Which;
        var argument = invocation.Arguments.Single(a => a.Syntax == call.ArgumentList.Arguments.Last());
        argument.Parameter!.Type.Name.Should().Be(nameof(PageOptions));
    }

    private static CSharpCompilation Compile(string expression)
    {
        var source = $$"""
                       using AppShell.Avalonia.Navigation.Registration;
                       using AppShell.Avalonia.Navigation.Contracts;
                       using AppShell.Avalonia.Navigation.Pages;
                       using AppShell.Avalonia.Navigation.Regions;
                       using AppShell.Avalonia.Navigation.Sections;
                       using System.Threading;
                       sealed class Resource : System.IAsyncDisposable
                       {
                           public System.Threading.Tasks.ValueTask DisposeAsync() => default;
                       }
                       class Caller
                       {
                           void Open(NavigationRegion n, INavigator nav, IPageNavigator pages,
                               IPageResultNavigator results, ShellPageTarget plain, ShellPageTarget<int> target,
                               ShellPageTarget<int, string> picker, object viewModel, PageOptions options, CancellationToken token)
                           {
                               {{expression}};
                           }
                       }
                       """;
        return CompileSource(source);
    }

    internal static CSharpCompilation CompileSource(string source)
    {
        var syntax = CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken);
        return CSharpCompilation.Create("UserApp", [syntax], _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }
}
