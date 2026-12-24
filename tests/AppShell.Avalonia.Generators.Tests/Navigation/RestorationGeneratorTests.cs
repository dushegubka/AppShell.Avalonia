namespace AppShell.Avalonia.Generators.Tests.Navigation;

using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class RestorationGeneratorTests
{
    [Theory]
    [InlineData(" ", "other", "ASHELL028")]
    [InlineData("same", "same", "ASHELL029")]
    public void InvalidKeys_ReportTheConflictingAttribute(string first, string second, string id)
    {
        // Arrange
        var compilation = NavigationApiTests.CompileSource($$"""
                                                             using AppShell.Avalonia.Navigation.Registration;
                                                             using Avalonia.Controls;
                                                             class A { }
                                                             class B { }
                                                             [AppShellPage<A>(RestoreKey = "{{first}}")] class FirstPage : ContentPage { }
                                                             [AppShellPage<B>(RestoreKey = "{{second}}")] class SecondPage : ContentPage { }
                                                             """);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        // Act
        driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics,
            TestContext.Current.CancellationToken);

        // Assert
        diagnostics.Should().Contain(d => d.Id == id && d.Location.IsInSource);
    }

    [Theory]
    [InlineData("PageContext<int, string>", 1)]
    [InlineData("PageContext<int>", 0)]
    public void IneligibleContracts_ReportThePageAttribute(string context, int version)
    {
        // Arrange
        var compilation = NavigationApiTests.CompileSource($$"""
                                                             using AppShell.Avalonia.Navigation.Registration;
                                                             using AppShell.Avalonia.Navigation.Pages;
                                                             using Avalonia.Controls;
                                                             class TestViewModel
                                                             {
                                                                 public TestViewModel({{context}} input) { }
                                                             }
                                                             [AppShellPage<TestViewModel>(RestoreKey = "entry", RestoreVersion = {{version}})]
                                                             class DraftPage : ContentPage { }
                                                             """);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        // Act
        driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics,
            TestContext.Current.CancellationToken);

        // Assert
        diagnostics.Should().ContainSingle(d => d.Id == "ASHELL028" && d.Location.IsInSource);
    }

    [Fact]
    public void StatefulPage_GeneratesTypedRegistrationWithoutReflection()
    {
        // Arrange
        var compilation = NavigationApiTests.CompileSource("""
                                                           using AppShell.Avalonia.Navigation.Registration;
                                                           using AppShell.Avalonia.Navigation.State;
                                                           using AppShell.Avalonia.Navigation.Pages;
                                                           using Avalonia.Controls;
                                                           class TestViewModel : IRestorable<string>
                                                           {
                                                               public TestViewModel(PageContext<int> input) { }
                                                               public string Capture() => "text";
                                                               public void Restore(string state) { }
                                                           }
                                                           [AppShellPage<TestViewModel>(RestoreKey = "draft.v1")]
                                                           class RegisterRestorablePagesPage : ContentPage { }
                                                           """);
        var token = TestContext.Current.CancellationToken;
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        // Act
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var issues, token);

        // Assert
        issues.Should().BeEmpty();
        output.GetDiagnostics(token).Where(d => d.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var source = driver.GetRunResult().GeneratedTrees.Single(t => t.FilePath.EndsWith("AppShellPages.g.cs",
            StringComparison.Ordinal)).GetText(token).ToString();
        source.Should().Contain("draft.v1").And.NotContain("MakeGenericType").And.NotContain("Activator.");
    }
}
