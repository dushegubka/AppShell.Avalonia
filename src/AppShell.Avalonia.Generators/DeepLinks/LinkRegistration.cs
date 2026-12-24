namespace AppShell.Avalonia.Generators.DeepLinks;

using global::AppShell.Avalonia.Navigation.DeepLinks.Routing;
using Analysis;
using Navigation;
using Overlays;
using Emission;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

internal static class LinkRegistration
{
    private const string AttributeName = "AppShell.Avalonia.Navigation.DeepLinks.DeepLinkAttribute";

    internal static void CheckUnregistered(IncrementalGeneratorInitializationContext context)
    {
        var orphans = context.SyntaxProvider.ForAttributeWithMetadataName(AttributeName, static (_, _) => true,
            static (target, token) =>
            {
                var view = target.TargetSymbol;
                var compilation = target.SemanticModel.Compilation;
                var page = compilation.GetTypeByMetadataName(PageRegistration.PageAttribute);
                var form = compilation.GetTypeByMetadataName(OverlayRegistration.OverlayAttribute);
                var count = view.GetAttributes().Count(attribute => attribute.AttributeClass is { } marker &&
                                                                    (SymbolEqualityComparer.Default.Equals(
                                                                         marker.OriginalDefinition, page) ||
                                                                     SymbolEqualityComparer.Default.Equals(
                                                                         marker.OriginalDefinition, form)));
                return count == 1
                    ? null
                    : Diagnostic.Create(LinkDiagnostics.Target,
                        target.Attributes[0].ApplicationSyntaxReference?.GetSyntax(token).GetLocation(), view.Name);
            }).Where(static diagnostic => diagnostic is not null);
        context.RegisterSourceOutput(orphans, static (output, error) => output.ReportDiagnostic(error!));
    }

    internal static void Read(ViewRegistration entry, INamedTypeSymbol view, INamedTypeSymbol? contract, bool form,
        CancellationToken token)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var attribute in view.GetAttributes()
                     .Where(a => a.AttributeClass?.ToDisplayString() == AttributeName))
        {
            var location = attribute.ApplicationSyntaxReference?.GetSyntax(token).GetLocation();
            var text = attribute.ConstructorArguments.FirstOrDefault().Value as string ?? "";
            if (LinkPattern.Parse(text) is not { } pattern)
            {
                entry.Errors.Add(Diagnostic.Create(LinkDiagnostics.InvalidPattern, location, text));
                continue;
            }

            if (entry.Links.FirstOrDefault(link => pattern.Conflicts(link.Pattern, false)).Pattern is { } duplicate)
            {
                entry.Errors.Add(Diagnostic.Create(LinkDiagnostics.Conflict, location, text, duplicate.Text));
                continue;
            }

            if (form && attribute.NamedArguments.Any(pair => pair.Key != "Name") ||
                contract is null && pattern.Segments.Any(static segment => segment.Parameter))
            {
                entry.Errors.Add(Diagnostic.Create(LinkDiagnostics.Target, location, view.Name));
                continue;
            }

            var name = Named(attribute, "Name") as string;
            if (name is not null && (string.IsNullOrWhiteSpace(name) || !names.Add(name)))
            {
                entry.Errors.Add(Diagnostic.Create(LinkDiagnostics.Conflict, location, text, name));
                continue;
            }

            if (Named(attribute, "Reuse") is int reuse &&
                (reuse < 0 || reuse > 2 || reuse != 0 && contract?.Arity == 2) ||
                Named(attribute, "DuplicatePolicy") is int policy && policy is < 0 or > 3 ||
                Named(attribute, "Section") is string section && string.IsNullOrWhiteSpace(section))
            {
                entry.Errors.Add(Diagnostic.Create(LinkDiagnostics.Target, location, view.Name));
                continue;
            }

            var args = "links, " + Quote(text) + ", ";
            var suffix = name is null ? "" : ", name: " + Quote(name);
            var options = PageOptions(attribute, contract is null);
            if (contract is null)
            {
                entry.Links.Add((pattern, location,
                    $"DeepLinkTargets.MapViewModel<{entry.ViewModel}>({args}{options ?? "null"}{suffix});"));
                continue;
            }

            var binding = new LinkBindingEmitter(entry.Errors, location).Build(contract.TypeArguments[0], pattern);
            if (binding is null)
            {
                continue;
            }

            var configure = options is null ? "" : ", static input => " + options;
            var call = form
                ? $"DeepLinkTargets.MapForm({args}AppShellOverlays.{entry.Name}, {binding}{suffix});"
                : $"DeepLinkTargets.MapPage({args}AppShellPages.{entry.Name}, {binding}{configure}{suffix});";
            entry.Links.Add((pattern, location, call));
        }
    }

    internal static void Emit(SourceProductionContext output, string rootNamespace, string pages, string overlays)
    {
        if (pages.Length == 0 && overlays.Length == 0)
        {
            return;
        }

        var source = $$"""
                       // <auto-generated/>
                       #nullable enable
                       namespace {{rootNamespace}};
                       using global::Microsoft.Extensions.DependencyInjection;
                       using global::AppShell.Avalonia.Navigation.DeepLinks;
                       internal static class AppShellGeneratedLinks
                       {
                           internal static void Pages(ShellDeepLinks links) { {{pages}} }
                           internal static void Forms(ShellDeepLinks links) { {{overlays}} }
                       }
                       """;
        GeneratedSource.Add(output, source, string.Empty, string.Empty, "AppShellLinks.g.cs");
    }

    private static object? Named(AttributeData attribute, string key) =>
        attribute.NamedArguments.FirstOrDefault(pair => pair.Key == key).Value.Value;

    private static string Quote(string text) => SymbolDisplay.FormatLiteral(text, true);

    private static string? PageOptions(AttributeData attribute, bool noInput)
    {
        const string Pages = "global::AppShell.Avalonia.Navigation.Pages.";
        var fields = new List<string>();
        if (Named(attribute, "Section") is string section)
        {
            fields.Add("Section = new global::AppShell.Avalonia.Navigation.Sections.ShellSectionId(" + Quote(section) +
                       ")");
        }

        if (Named(attribute, "ReturnToPreviousSectionOnBack") is true)
        {
            fields.Add("ReturnToPreviousSectionOnBack = true");
        }

        var reuse = Named(attribute, "Reuse") as int? ?? 0;
        var duplicates = Named(attribute, "DuplicatePolicy") as int? ?? 0;
        if (duplicates != 0)
        {
            fields.Add($"DuplicatePolicy = ({Pages}ShellPageDuplicatePolicy){duplicates}");
        }

        if (reuse != 0)
        {
            fields.Add($"Reuse = ({Pages}ShellPageReuse){reuse}");
            var key = noInput
                ? Quote((string)attribute.ConstructorArguments[0].Value!)
                : "(" + Quote((string)attribute.ConstructorArguments[0].Value!) + ", input)";
            fields.Add($"Key = new {Pages}ShellPageKey({key})");
        }

        return fields.Count == 0 ? null : $"new {Pages}PageOptions {{ {string.Join(", ", fields)} }}";
    }
}
