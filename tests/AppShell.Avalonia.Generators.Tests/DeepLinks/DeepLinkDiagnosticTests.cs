namespace AppShell.Avalonia.Generators.Tests.DeepLinks;

using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using global::AppShell.Avalonia.Navigation.DeepLinks;

public sealed class DeepLinkDiagnosticTests
{
    [Fact]
    public void CreateUri_PrefersTheExactPropertyNameWhenCasingDiffers()
    {
        var token = TestContext.Current.CancellationToken;
        var compilation = Navigation.NavigationApiTests.CompileSource("""
                                                                      using AppShell.Avalonia.Navigation.DeepLinks;
                                                                      using AppShell.Avalonia.Navigation.Registration;
                                                                      using AppShell.Avalonia.Navigation.Pages;
                                                                      public sealed class Input
                                                                      {
                                                                          public int ID => 99;
                                                                          public int Id { get; }
                                                                          public Input(int Id) => this.Id = Id;
                                                                      }
                                                                      public sealed class Model { public Model(PageContext<Input> data) { } }
                                                                      [AppShellPage<Model>, DeepLink("/orders/{Id}")]
                                                                      public sealed class OrderPage : Avalonia.Controls.ContentPage { }
                                                                      public static class Probe
                                                                      {
                                                                          public static string Create()
                                                                          {
                                                                              var links = new AppShell.Avalonia.Navigation.Session.AppShellSession().Navigation.Links;
                                                                              AppShellGenerated.AppShellGeneratedLinks.Pages(links);
                                                                              return links.CreateUri(AppShellGenerated.AppShellPages.Order, new Input(42)).ToString();
                                                                          }
                                                                      }
                                                                      """).AddReferences(
            MetadataReference.CreateFromFile(typeof(Uri).Assembly.Location));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics, token);

        diagnostics.Should().BeEmpty();
        using var buffer = new System.IO.MemoryStream();
        var result = output.Emit(buffer, cancellationToken: token);
        Assert.True(result.Success, string.Join(" ", result.Diagnostics));
        var assembly = System.Reflection.Assembly.Load(buffer.ToArray());
        var uri = assembly.GetType("Probe")!.GetMethod("Create")!.Invoke(null, null);
        Assert.Equal("/orders/42", uri);
    }

    private static readonly MetadataReference[] _references =
    [
        MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
        MetadataReference.CreateFromFile(System.Reflection.Assembly.Load("System.Runtime").Location),
        MetadataReference.CreateFromFile(typeof(global::Avalonia.Controls.ContentPage).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(global::Avalonia.AvaloniaObject).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(DeepLinkAttribute).Assembly.Location)
    ];

    [Theory]
    [InlineData("record Input(int Id) { public required string Label; }", false)]
    [InlineData("record Parent { public required string Label { get; init; } } record Input(int Id) : Parent;", false)]
    [InlineData(
        "class Input { [System.Obsolete(\"old\", true)] public Input(int id) { Id = id; } public int Id { get; } }",
        false)]
    [InlineData(
        "class Input { [System.Diagnostics.CodeAnalysis.SetsRequiredMembers] public Input(int id) { Id = id; } public required int Id { get; init; } }",
        true)]
    public void InputConstructor_ValidatesRequiredMembersBeforeEmittingCode(string input, bool valid)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var compilation = Navigation.NavigationApiTests.CompileSource($$"""
                                                                        using AppShell.Avalonia.Navigation.DeepLinks;
                                                                        using AppShell.Avalonia.Navigation.Registration;
                                                                        using AppShell.Avalonia.Navigation.Pages;
                                                                        {{input}}
                                                                        internal sealed class TestViewModel
                                                                        {
                                                                            public TestViewModel(PageContext<Input> input) { }
                                                                        }
                                                                        [AppShellPage<TestViewModel>]
                                                                        [DeepLink("/orders/{id:int}")]
                                                                        internal sealed class OrderPage : Avalonia.Controls.ContentPage
                                                                        {
                                                                            public OrderPage(TestViewModel viewModel) { }
                                                                        }
                                                                        """);
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());

        // Act
        driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics, token);

        // Assert
        if (valid)
        {
            diagnostics.Should().BeEmpty();
            output.SyntaxTrees.Should().ContainSingle(tree =>
                tree.FilePath.EndsWith("AppShellLinks.g.cs", StringComparison.Ordinal));
        }
        else
        {
            diagnostics.Should().ContainSingle(item => item.Id == "ASHELL014" && item.Location.IsInSource);
        }

        output.GetDiagnostics(token).Should().NotContain(item => item.Severity == DiagnosticSeverity.Error);
    }

    [Theory]
    [InlineData(
        "[DeepLink(\"/orders\", DuplicatePolicy = (AppShell.Avalonia.Navigation.Pages.ShellPageDuplicatePolicy)999)]",
        "record Input(int Id);", "ASHELL017")]
    [InlineData("[DeepLink(\"/orders/{id\")]", "record Input(int Id);", "ASHELL010")]
    [InlineData("[DeepLink(\"/orders/{id}\")][DeepLink(\"/orders/{id}\")]", "record Input(int Id);", "ASHELL011")]
    [InlineData("[DeepLink(\"/orders/{id:int}\")][DeepLink(\"/orders/{id:long}\")]", "record Input(int Id);",
        "ASHELL011")]
    [InlineData("[DeepLink(\"/orders/{missing}\")]", "record Input(int Id);", "ASHELL012")]
    [InlineData("[DeepLink(\"/orders/{id?}\")]", "record Input(int Id);", "ASHELL012")]
    [InlineData("[DeepLink(\"/orders/{id:guid}\")]", "record Input(int Id);", "ASHELL013")]
    [InlineData("[DeepLink(\"/orders\")]", "class Input { private Input() {} }", "ASHELL014")]
    [InlineData("[DeepLink(\"/orders/{id}\")]",
        "class Input { public int ID => 99; public int Id { get; } public Input(int id) => Id = id; }", "ASHELL014")]
    [InlineData("[DeepLink(\"/orders\")]", "record Input(object Payload);", "ASHELL015")]
    [InlineData("[DeepLink(\"/orders\")]", "record Input(int Id, [DeepLinkParameter(\"id\")] int Other);", "ASHELL016")]
    [InlineData("[DeepLink(\"/a\", Name=\"x\")][DeepLink(\"/b\", Name=\"x\")]", "record Input(int Id);", "ASHELL011")]
    public void InvalidRoute_ReportsAnErrorAtTheAttribute(string attributes, string input, string expected)
    {
        var source = $$"""
                       using AppShell.Avalonia.Navigation.DeepLinks;
                       using AppShell.Avalonia.Navigation.Registration;
                       using AppShell.Avalonia.Navigation.Contracts;
                       using AppShell.Avalonia.Navigation.Pages;
                       {{input}}
                       internal sealed class TestViewModel
                       {
                           public TestViewModel(PageContext<Input> input) { }
                       }
                       [AppShellPage<TestViewModel>]
                       {{attributes}}
                       internal sealed class OrderPage : Avalonia.Controls.ContentPage
                       {
                           public OrderPage(TestViewModel viewModel) { }
                       }
                       """;
        var syntax = CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken);
        var compilation = CSharpCompilation.Create("LinksTest", [syntax], _references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());
        var result = driver.RunGenerators(compilation, TestContext.Current.CancellationToken).GetRunResult();

        result.Diagnostics.Should().Contain(diagnostic => diagnostic.Id == expected &&
                                                          diagnostic.Severity == DiagnosticSeverity.Error &&
                                                          diagnostic.Location.IsInSource);
        result.Results.Single().Exception.Should().BeNull();
    }
}
