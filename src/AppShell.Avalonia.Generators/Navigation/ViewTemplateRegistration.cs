namespace AppShell.Avalonia.Generators.Navigation;

using System.Collections.Immutable;
using Analysis;
using Emission;
using Microsoft.CodeAnalysis;

internal static class ViewTemplateRegistration
{
    private const string AttributeName = "AppShell.Avalonia.Navigation.Registration.AppShellViewAttribute`1";
    private const string ControlName = "Avalonia.Controls.Control";

    private const string InvalidViewMessage = "Cannot map '{0}' to '{1}'. {2}.";
    private const string InvalidTypes = "Use an accessible Avalonia control and an accessible concrete ViewModel";

    private const string InvalidConstructor =
        "Provide a public constructor with no parameters or just the ViewModel by value. " +
        "Avoid Obsolete(error: true) and service parameters. For required members, initialize them in the constructor and mark it with SetsRequiredMembers";

    private const string DuplicateViewMessage =
        "Both '{1}' and '{2}' map to '{0}'. Keep AppShellView on one view per ViewModel in this assembly.";

    private static readonly DiagnosticDescriptor _invalid = new(
        "ASHELL026", "Invalid AppShell view template", InvalidViewMessage, "AppShell",
        DiagnosticSeverity.Error, isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor _duplicate = new(
        "ASHELL027", "Ambiguous AppShell view template", DuplicateViewMessage, "AppShell",
        DiagnosticSeverity.Error, isEnabledByDefault: true);

    internal static void Register(IncrementalGeneratorInitializationContext context,
        IncrementalValueProvider<string> root)
    {
        var entries = context.SyntaxProvider.ForAttributeWithMetadataName(AttributeName, static (_, _) => true, Analyze)
            .Collect();
        context.RegisterSourceOutput(entries.SelectMany(static (items, _) => Validate(items)),
            static (output, error) => output.ReportDiagnostic(error));

        var template = entries.Select(static (items, _) => ViewTemplateSource.Build(items));
        context.RegisterSourceOutput(template.Combine(root), static (output, pair) =>
        {
            if (pair.Left.Length != 0)
            {
                GeneratedSource.Add(output, $"namespace {pair.Right};\n{pair.Left}", string.Empty, string.Empty,
                    "AppShellViews.g.cs");
            }
        });
    }

    private static ViewRegistration Analyze(GeneratorAttributeSyntaxContext target, CancellationToken token)
    {
        var view = (INamedTypeSymbol)target.TargetSymbol;
        var attribute = target.Attributes[0];
        var viewModel = attribute.AttributeClass!.TypeArguments[0];
        var location = attribute.ApplicationSyntaxReference?.GetSyntax(token).GetLocation() ??
                       target.TargetNode.GetLocation();
        var entry = new ViewRegistration(GeneratorSymbols.TypeName(view), GeneratorSymbols.TypeName(viewModel), null,
            location);
        if (entry.RejectObsoleteType(GeneratorSymbols.FindObsoleteInHierarchy(view) ??
                                     GeneratorSymbols.FindObsoleteInHierarchy(viewModel)))
        {
            return entry;
        }

        if (viewModel.TypeKind != TypeKind.Class || viewModel.IsAbstract ||
            !GeneratorSymbols.IsValidView(view, viewModel, target.SemanticModel.Compilation, ControlName))
        {
            return entry.Fail(_invalid, entry.ViewModel, entry.View, InvalidTypes);
        }

        if (!ViewFactory.TryBuildTemplate(view, viewModel, target.SemanticModel.Compilation, out var factory))
        {
            return entry.Fail(_invalid, entry.ViewModel, entry.View, InvalidConstructor);
        }

        entry.Mapping = factory;
        return entry;
    }

    private static IEnumerable<Diagnostic> Validate(ImmutableArray<ViewRegistration> entries)
    {
        foreach (var group in entries.GroupBy(entry => entry.ViewModel, StringComparer.Ordinal))
        {
            var first = group.FirstOrDefault(entry => entry.Mapping is not null);
            var second = group.FirstOrDefault(entry => entry.Mapping is not null && entry != first);
            foreach (var entry in group)
            {
                if (second is not null && entry.Mapping is not null)
                {
                    var other = entry == first ? second : first!;
                    yield return Diagnostic.Create(_duplicate, entry.Location, new[] { other.Location },
                        entry.ViewModel, entry.View, other.View);
                }

                foreach (var error in entry.Errors)
                {
                    yield return error;
                }
            }
        }
    }
}
