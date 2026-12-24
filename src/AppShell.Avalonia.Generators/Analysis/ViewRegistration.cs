namespace AppShell.Avalonia.Generators.Analysis;

using global::AppShell.Avalonia.Navigation.DeepLinks.Routing;
using Microsoft.CodeAnalysis;

/// <summary>Analysis result for a single declaration. Symbols and Compilation never enter the aggregate.</summary>
internal sealed class ViewRegistration
{
    private const string ObsoleteTypeTitle = "Obsolete AppShell registration type";

    private const string ObsoleteTypeMessage =
        "Cannot register '{0}' because it uses type '{1}', which is marked obsolete with error";

    private static readonly DiagnosticDescriptor _obsoleteType = new(
        "ASHELL030", ObsoleteTypeTitle, ObsoleteTypeMessage, "AppShell", DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal ViewRegistration(string view, string viewModel, string? name, Location location)
    {
        View = view;
        ViewModel = viewModel;
        Name = name;
        Location = location;
    }

    internal string View { get; }
    internal string ViewModel { get; }
    internal string? Name { get; }
    internal Location Location { get; }
    internal string? RestoreKey { get; set; }
    internal string? Mapping { get; set; }
    internal string? Target { get; set; }
    internal (string Catalog, string Type)? Export { get; set; }
    internal List<Diagnostic> Errors { get; } = [];
    internal List<(LinkPattern Pattern, Location? Location, string Call)> Links { get; } = [];

    internal ViewRegistration Fail(DiagnosticDescriptor descriptor, params object[] args)
    {
        Errors.Add(Diagnostic.Create(descriptor, Location, args));
        return this;
    }

    internal bool RejectObsoleteType(INamedTypeSymbol? obsolete)
    {
        if (obsolete is null)
        {
            return false;
        }

        Fail(_obsoleteType, View, GeneratorSymbols.TypeName(obsolete));
        return true;
    }
}
