namespace AppShell.Avalonia.Generators.Tests.Navigation;

using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

public sealed class ContractUsageTests
{
    [Theory]
    [InlineData("Pane.GetGroup(host).Add(42)", "CS1061")]
    [InlineData("Pane.GetGroup(host).Resize(42)", "CS1061")]
    [InlineData("Pane.GetState(child).IsAvailable = true", "CS0200")]
    [InlineData("Pane.GetGroup(host).Primary.IsAvailable = false", "CS0200")]
    [InlineData("Pane.GetState(child).Select()", null)]
    [InlineData("new PaneGroup().Add(42).IsAvailable = false", null)]
    public void Pane_OnlyManualGroupsExposeWrites(string statement, string? expected)
    {
        // Arrange
        var source = $$"""
                       using AppShell.Avalonia.Navigation.Panes;
                       using Avalonia.Controls;
                       class Consumer
                       {
                           void Test(Panel host, Control child)
                           {
                               {{statement}};
                           }
                       }
                       """;
        var token = TestContext.Current.CancellationToken;

        // Act
        var errors = NavigationApiTests.CompileSource(source).GetDiagnostics(token)
            .Where(item => item.Severity == DiagnosticSeverity.Error);

        // Assert
        if (expected is null)
        {
            errors.Should().BeEmpty();
        }
        else
        {
            errors.Should().ContainSingle().Which.Id.Should().Be(expected);
        }
    }

    [Theory]
    [InlineData("new ShellPageRequest(target)", "ASHELL022")]
    [InlineData("new ShellPageContent(target)", "ASHELL022")]
    [InlineData("nav.PushViewModelAsync(target)", "ASHELL022")]
    [InlineData("nav.PushViewModelAsync((object)target)", "ASHELL022")]
    [InlineData("new ShellPageRequest((object)target)", "ASHELL022")]
    [InlineData("nav.PushViewModelAsync(viewModel)", null)]
    [InlineData("new ShellPageRequest(viewModel)", null)]
    [InlineData("nav.ReplaceAsync(ShellPageTarget.ForRegistration<TestViewModel>())", "ASHELL023")]
    [InlineData("nav.PushForResultAsync(ShellPageTarget<int, bool>.ForRegistration<TestViewModel>(), 1)", "ASHELL023")]
    [InlineData("nav.PushAsync(target, 1)", null)]
    [InlineData("nav.PushAsync(ForRegistration(), 1)", null)]
    [InlineData("ShellPageTarget<int>.ForRegistration<TestViewModel>()", null)]
    [InlineData("nav.PushAsync(ShellPageTarget<int>.ForRegistration<TestViewModel>(), 1)", "ASHELL023")]
    [InlineData("LifecycleOperation.Create(Load).While(s => s.IsCurrent).RestartOn(signal).While(s => !s.IsBackground)",
        "ASHELL024")]
    [InlineData("LifecycleOperation.Create(Load).While(s => s.IsCurrent && !s.IsBackground)", null)]
    [InlineData("LifecycleOperation.WhileCurrent(Load).While(s => !s.IsBackground)", null)]
    [InlineData("new TestViewModel().While().While()", null)]
    public async Task KnownUsage_ReportsOnlyTheUnsafeCall(string call, string? expected)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var source = $$"""
                       using AppShell.Avalonia.Lifecycle;
                       using AppShell.Avalonia.Navigation.Contracts;
                       using AppShell.Avalonia.Navigation.Registration;
                       using AppShell.Avalonia.Navigation.Pages;
                       using System.Threading;
                       using System.Threading.Tasks;
                       class TestViewModel
                       {
                           public TestViewModel While() => this;
                           static ShellPageTarget<int> ForRegistration() => throw new System.NotSupportedException();
                           Task Load(CancellationToken token) => Task.CompletedTask;
                           void Use(INavigator nav, ShellPageTarget<int> target, object viewModel, System.IObservable<int> signal)
                           {
                               {{call}};
                           }
                       }
                       """;
        var compilation = NavigationApiTests.CompileSource(source);

        // Act
        var diagnostics = await compilation
            .WithAnalyzers([new global::AppShell.Avalonia.Generators.Analysis.ContractUsageAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(token);

        // Assert
        compilation.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        if (expected is null)
        {
            diagnostics.Should().BeEmpty();
        }
        else
        {
            diagnostics.Should().ContainSingle().Which.Id.Should().Be(expected);
            diagnostics.Single().Location.IsInSource.Should().BeTrue();
        }
    }

    [Fact]
    public void Aliases_SameClassNames_PropagateToGeneratedPageAndFormLinks()
    {
        // Arrange
        const string Source = """
                              using AppShell.Avalonia.Navigation.Registration;
                              using AppShell.Avalonia.Overlays.Registration;
                              using AppShell.Avalonia.Navigation.DeepLinks;
                              using AppShell.Avalonia.Navigation.Pages;
                              using AppShell.Avalonia.Overlays.Results;
                              using Avalonia.Controls;
                              namespace Orders
                              {
                                  internal class TestViewModel { public TestViewModel(PageContext<int> data) { } }
                                  [AppShellPage<TestViewModel>(Name = "OrderDetails"), DeepLink("mail://orders/{id:int}")]
                                  internal sealed class DetailsPage : ContentPage { }
                                  internal class Form { public Form(OverlayContext<int, bool> data) { } }
                                  [AppShellOverlay<Form>(Name = "OrderFilter"), DeepLink("mail://filter/{id:int}")]
                                  internal sealed class FilterView : UserControl { }
                              }
                              namespace Sales
                              {
                                  internal class TestViewModel { }
                                  [AppShellPage<TestViewModel>(Name = "SaleDetails")]
                                  internal sealed class DetailsPage : ContentPage { }
                                  internal class Form { public Form(OverlayContext<int, bool> data) { } }
                                  [AppShellOverlay<Form>(Name = "SaleFilter")]
                                  internal sealed class FilterView : UserControl { }
                              }
                              """;
        var token = TestContext.Current.CancellationToken;
        var compilation = NavigationApiTests.CompileSource(Source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        // Act
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var diagnostics, token);

        // Assert
        diagnostics.Should().BeEmpty();
        updated.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var links = driver.GetRunResult().GeneratedTrees
            .Single(t => t.FilePath.EndsWith("AppShellLinks.g.cs", StringComparison.Ordinal));
        links.ToString().Should().Contain("AppShellPages.OrderDetails").And.Contain("AppShellOverlays.OrderFilter");
        updated.GetTypeByMetadataName("AppShellGenerated.AppShellPages")!.GetMembers("SaleDetails").Should()
            .ContainSingle();
        updated.GetTypeByMetadataName("AppShellGenerated.AppShellOverlays")!.GetMembers("SaleFilter").Should()
            .ContainSingle();
    }

    [Theory]
    [InlineData("Ex\u200Disting", "ASHELL025")]
    [InlineData("class", "ASHELL025")]
    [InlineData("", "ASHELL025")]
    [InlineData("Invalid-name", "ASHELL025")]
    [InlineData("Existing", "ASHELL006")]
    [InlineData("AppShellPages", "ASHELL006")]
    public void Alias_InvalidOrDuplicateName_PointsToOriginalSource(string name, string expected)
    {
        // Arrange
        var source = $$"""
                       using AppShell.Avalonia.Navigation.Registration;
                       using Avalonia.Controls;
                       internal class First { }
                       internal class Second
                       {
                           public Second(AppShell.Avalonia.Navigation.Pages.PageContext<int> context) { }
                       }
                       [AppShellPage<First>]
                       internal sealed class ExistingPage : ContentPage { }
                       [AppShellPage<Second>(Name = "{{name}}")]
                       [AppShell.Avalonia.Navigation.DeepLinks.DeepLink("test://alias/{id:int}")]
                       internal sealed class OtherPage : ContentPage { }
                       """;
        var token = TestContext.Current.CancellationToken;
        var compilation = NavigationApiTests.CompileSource(source);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        // Act
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var updated, out var diagnostics, token);

        // Assert
        diagnostics.Should().ContainSingle().Which.Id.Should().Be(expected);
        diagnostics.Single().Location.SourceTree.Should().BeSameAs(compilation.SyntaxTrees.Single());
        updated.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
    }
}
