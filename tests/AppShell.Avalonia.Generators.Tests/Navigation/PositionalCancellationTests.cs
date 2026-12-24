namespace AppShell.Avalonia.Generators.Tests.Navigation;

using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

public sealed class PositionalCancellationTests
{
    [Theory]
    [InlineData("nav.PushAsync<ContentPage>(", "IPageNavigator", true, "new()")]
    [InlineData("nav.PushViewModelAsync<object>(", "IPageNavigator", true, "new()")]
    [InlineData("nav.PushViewModelAsync(viewModel, ", "IPageNavigator", true, "new()")]
    [InlineData("pages.PushAsync<ContentPage>(", "IPageNavigator", true, "new()")]
    [InlineData("pages.PushViewModelAsync<object>(", "IPageNavigator", true, "new()")]
    [InlineData("pages.PushViewModelAsync(viewModel, ", "IPageNavigator", true, "new()")]
    [InlineData("nav.BottomSheets.ShowAsync(target, 42, ", "IBottomSheetService", true, "new([0.3, 0.6])")]
    [InlineData("context.ShowChildAsync(target, 42, presentation, ", "OverlayContext", false, "new()")]
    [InlineData("toasts.Notify(message, ", "IToastService", true, "new()")]
    [InlineData("toasts.ShowAsync(message, ", "IToastService", true, "new(1)")]
    [InlineData("toasts.ShowAtAsync(point, message, ", "IToastService", true, "new(1)")]
    public void PositionalToken_BindsShortcutWhileExistingArgumentsKeepInstanceMethod(string call,
        string instanceType, bool acceptsNull, string constructor)
    {
        var source = $$"""
                       using System.Threading;
                       using Avalonia;
                       using Avalonia.Controls;
                       using AppShell.Avalonia.Navigation.Contracts;
                       using AppShell.Avalonia.Overlays.BottomSheets;
                       using AppShell.Avalonia.Overlays.Modals;
                       using AppShell.Avalonia.Overlays.Registration;
                       using AppShell.Avalonia.Overlays.Results;
                       using AppShell.Avalonia.Overlays.Toasts;

                       class Consumer
                       {
                           void Call(INavigator nav, IPageNavigator pages, IToastService toasts, ShellOverlayTarget<int, int> target,
                               CancellationToken token, object viewModel, Point point, string message,
                               OverlayContext<int, int> context, ModalPresentation presentation)
                           {
                               {{call}}token);
                               {{call}}default);
                               {{call}}{{(acceptsNull ? "null" : "default")}});
                               {{call}}{{constructor}});
                               {{call}}cancellationToken: token);
                           }
                       }
                       """;
        var compilation = NavigationApiTests.CompileSource(source);
        var cancellationToken = TestContext.Current.CancellationToken;
        var tree = compilation.SyntaxTrees.Single();
        var semanticModel = compilation.GetSemanticModel(tree);
        var invocations = tree.GetRoot(cancellationToken).DescendantNodes().OfType<InvocationExpressionSyntax>()
            .ToArray();

        compilation.GetDiagnostics(cancellationToken).Should()
            .NotContain(item => item.Severity == DiagnosticSeverity.Error);
        invocations.Should().HaveCount(5);

        var positional = (IMethodSymbol)semanticModel.GetSymbolInfo(invocations[0], cancellationToken).Symbol!;
        positional.IsExtensionMethod.Should().BeTrue();
        foreach (var invocation in invocations.Skip(1))
        {
            var existing = (IMethodSymbol)semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol!;
            existing.ContainingType.Name.Should().Be(instanceType);
        }
    }
}
