namespace AppShell.Avalonia.Generators.Tests.Navigation;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

internal sealed class RootNamespaceProvider : AnalyzerConfigOptionsProvider
{
    public RootNamespaceProvider(string root)
    {
        GlobalOptions = new RootNamespaceOptions(root);
    }

    public override AnalyzerConfigOptions GlobalOptions { get; }
    public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => GlobalOptions;
    public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => GlobalOptions;
}
