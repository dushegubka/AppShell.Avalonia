namespace AppShell.Avalonia.Generators.DeepLinks;

using System.Collections.Immutable;
using System.Text;
using global::AppShell.Avalonia.Navigation.DeepLinks.Routing;
using Analysis;
using Emission;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

internal static class LinkRegistration
{
    private const string AttributeName = "AppShell.Avalonia.Navigation.DeepLinks.DeepLinkAttribute";
    private const string Page = "AppShell.Avalonia.Navigation.Registration.AppShellPageAttribute`1";
    private const string Overlay = "AppShell.Avalonia.Overlays.Registration.AppShellOverlayAttribute`1";
    private const string Input = "AppShell.Avalonia.Navigation.Pages.PageContext`1";
    private const string PageContext = "AppShell.Avalonia.Navigation.Pages.PageContext`2";
    private const string OverlayContext = "AppShell.Avalonia.Overlays.Results.OverlayContext`2";

    internal static bool HasLinks(INamedTypeSymbol view) => GeneratorSymbols.HasAttribute(view, AttributeName);

    internal static void Register(IncrementalGeneratorInitializationContext context,
        IncrementalValueProvider<ImmutableHashSet<string>> pageConflicts,
        IncrementalValueProvider<ImmutableHashSet<string>> formConflicts)
    {
        var views = context.SyntaxProvider.ForAttributeWithMetadataName(AttributeName, static (_, _) => true,
            static (target, _) => ((INamedTypeSymbol)target.TargetSymbol, target.SemanticModel.Compilation));
        var links = views.Collect().Combine(ApplicationRegistration.Namespace(context));
        context.RegisterSourceOutput(links.Combine(pageConflicts.Combine(formConflicts)),
            static (output, pair) => Emit(output, pair.Left.Left, pair.Left.Right, pair.Right.Left, pair.Right.Right));
    }

    private static void Emit(SourceProductionContext output, ImmutableArray<(INamedTypeSymbol, Compilation)> views,
        string rootNamespace, ImmutableHashSet<string> pageConflicts, ImmutableHashSet<string> formConflicts)
    {
        if (views.IsEmpty)
        {
            return;
        }

        var pages = new StringBuilder();
        var overlays = new StringBuilder();
        var seen = new List<LinkPattern>();
        var processed = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var (view, compilation) in views)
        {
            if (!processed.Add(view))
            {
                continue;
            }

            var names = new HashSet<string>(StringComparer.Ordinal);
            var page = FindModel(view, compilation, Page);
            var form = FindModel(view, compilation, Overlay);
            foreach (var attribute in view.GetAttributes()
                         .Where(a => a.AttributeClass?.ToDisplayString() == AttributeName))
            {
                var location = attribute.ApplicationSyntaxReference?.GetSyntax(output.CancellationToken).GetLocation();
                var text = attribute.ConstructorArguments.FirstOrDefault().Value as string ?? "";
                if (LinkPattern.Parse(text) is not { } pattern)
                {
                    output.ReportDiagnostic(Diagnostic.Create(LinkDiagnostics.InvalidPattern, location, text));
                    continue;
                }

                if (seen.FirstOrDefault(other => pattern.Conflicts(other, false)) is { } conflict)
                {
                    output.ReportDiagnostic(Diagnostic.Create(LinkDiagnostics.Conflict, location, text, conflict.Text));
                    continue;
                }

                seen.Add(pattern);
                if ((page is null) == (form is null) ||
                    !ViewModelDataContract.TryGet((page ?? form)!, compilation, page is null ? null : Input,
                        page is null ? OverlayContext : PageContext, out var contract) ||
                    form is not null &&
                    (contract is null || attribute.NamedArguments.Any(pair => pair.Key != "Name")) ||
                    contract is null && pattern.Segments.Any(static segment => segment.Parameter))
                {
                    output.ReportDiagnostic(Diagnostic.Create(LinkDiagnostics.Target, location, view.Name));
                    continue;
                }

                var name = Named(attribute, "Name") as string;
                if (name is not null && (string.IsNullOrWhiteSpace(name) || !names.Add(name)))
                {
                    output.ReportDiagnostic(Diagnostic.Create(LinkDiagnostics.Conflict, location, text, name));
                    continue;
                }

                if (Named(attribute, "Reuse") is int reuse &&
                    (reuse < 0 || reuse > 2 || reuse != 0 && contract?.Arity == 2) ||
                    Named(attribute, "DuplicatePolicy") is int policy && policy is < 0 or > 3 ||
                    Named(attribute, "Section") is string section && string.IsNullOrWhiteSpace(section))
                {
                    output.ReportDiagnostic(Diagnostic.Create(LinkDiagnostics.Target, location, view.Name));
                    continue;
                }

                var args = "links, " + Quote(text) + ", ";
                var suffix = name is null ? "" : ", name: " + Quote(name);
                var options = PageOptions(attribute, contract is null);
                if (contract is null)
                {
                    pages.Append(
                        $"DeepLinkTargets.MapViewModel<{GeneratorSymbols.TypeName(page!)}>({args}{options ?? "null"}{suffix});");
                    continue;
                }

                var binding = new LinkBindingEmitter(output, location).Build(contract.TypeArguments[0], pattern);
                if (binding is null)
                {
                    continue;
                }

                var target = page is null
                    ? GeneratedSource.TargetName(view, compilation, Overlay, "View")
                    : GeneratedSource.TargetName(view, compilation, Page, "Page");
                if (target is null || (page is null ? formConflicts : pageConflicts).Contains(target))
                {
                    // The view registration reports the invalid name on the original attribute.
                    continue;
                }

                if (page is null)
                {
                    overlays.Append($"DeepLinkTargets.MapForm({args}AppShellOverlays.{target}, {binding}{suffix});");
                }
                else
                {
                    var configure = options is null ? "" : ", static input => " + options;
                    pages.Append(
                        $"DeepLinkTargets.MapPage({args}AppShellPages.{target}, {binding}{configure}{suffix});");
                }
            }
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

    private static ITypeSymbol? FindModel(INamedTypeSymbol view, Compilation compilation, string attribute)
    {
        var symbol = compilation.GetTypeByMetadataName(attribute);
        return view.GetAttributes().FirstOrDefault(a => symbol is not null &&
                                                        SymbolEqualityComparer.Default.Equals(
                                                            a.AttributeClass?.OriginalDefinition, symbol))
            ?.AttributeClass?.TypeArguments[0];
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
