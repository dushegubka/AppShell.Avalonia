namespace AppShell.Avalonia.Generators.Tests.Navigation;

using Microsoft.CodeAnalysis.Diagnostics;

internal sealed class RootNamespaceOptions : AnalyzerConfigOptions
{
    private readonly string _root;

    public RootNamespaceOptions(string root)
    {
        _root = root;
    }

    public override bool TryGetValue(string key, out string value)
    {
        value = _root;
        return key == "build_property.RootNamespace";
    }
}
