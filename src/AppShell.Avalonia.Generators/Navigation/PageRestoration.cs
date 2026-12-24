namespace AppShell.Avalonia.Generators.Navigation;

using Analysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

internal static class PageRestoration
{
    private const string InvalidKeyMessage =
        "RestoreKey on '{0}' needs a non-blank key, a positive version, no page result and at most one accessible IRestorable state type";

    private const string DuplicateKeyMessage = "The page restore key '{0}' must be unique within the application";

    private static readonly DiagnosticDescriptor _invalid = new(
        "ASHELL028", "Invalid page restoration", InvalidKeyMessage, "AppShell",
        DiagnosticSeverity.Error, isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor Duplicate = new(
        "ASHELL029", "Duplicate restore key", DuplicateKeyMessage, "AppShell",
        DiagnosticSeverity.Error, isEnabledByDefault: true);

    internal static string Configure(ViewRegistration entry, AttributeData attribute, ITypeSymbol viewModel,
        INamedTypeSymbol? contract, Compilation compilation)
    {
        var key = attribute.NamedArguments.FirstOrDefault(pair => pair.Key == "RestoreKey").Value.Value as string;
        var version =
            attribute.NamedArguments.FirstOrDefault(pair => pair.Key == "RestoreVersion").Value.Value as int? ?? 1;
        if (key is null && version == 1)
        {
            return string.Empty;
        }

        var restorable = compilation.GetTypeByMetadataName("AppShell.Avalonia.Navigation.State.IRestorable`1");
        var states = viewModel.AllInterfaces.Where(type =>
            SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, restorable)).ToArray();
        if (string.IsNullOrWhiteSpace(key) || version <= 0 || contract?.Arity == 2 || states.Length > 1 ||
            states.Length == 1 && !GeneratorSymbols.IsAccessible(states[0].TypeArguments[0], compilation))
        {
            entry.Fail(_invalid, entry.View);
            return string.Empty;
        }

        entry.RestoreKey = key;
        var state = states.Length == 0
            ? string.Empty
            : "<" + GeneratorSymbols.TypeName(states[0].TypeArguments[0]) + ">";
        return $".WithRestoration{state}({SymbolDisplay.FormatLiteral(key!, true)}, {version})";
    }
}
