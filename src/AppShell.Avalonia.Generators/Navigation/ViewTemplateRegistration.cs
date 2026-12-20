namespace AppShell.Avalonia.Generators.Navigation;

using System.Collections.Immutable;
using Analysis;
using Emission;
using Microsoft.CodeAnalysis;

internal static class ViewTemplateRegistration
{
    private const string AttributeName = "AppShell.Avalonia.Navigation.Registration.AppShellViewAttribute`1";
    private const string ControlName = "Avalonia.Controls.Control";

    private const string InvalidViewMessage =
        "The view '{0}' must be an accessible Avalonia control with a public parameterless or model-only constructor and an accessible concrete model";

    private const string DuplicateViewMessage = "Multiple AppShell views map to the model '{0}' in this assembly";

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
        var model = attribute.AttributeClass!.TypeArguments[0];
        var location = attribute.ApplicationSyntaxReference?.GetSyntax(token).GetLocation() ??
                       target.TargetNode.GetLocation();
        var entry = new ViewRegistration(GeneratorSymbols.TypeName(view), GeneratorSymbols.TypeName(model), null,
            location);
        if (model.TypeKind != TypeKind.Class || model.IsAbstract ||
            !GeneratorSymbols.IsValidView(view, model, target.SemanticModel.Compilation, ControlName) ||
            !ViewFactory.TryBuildTemplate(view, model, out var factory))
        {
            return entry.Fail(_invalid, entry.View);
        }

        entry.Mapping = factory;
        return entry;
    }

    private static IEnumerable<Diagnostic> Validate(ImmutableArray<ViewRegistration> entries)
    {
        foreach (var group in entries.GroupBy(entry => entry.Model, StringComparer.Ordinal))
        {
            var ambiguous = group.Count(entry => entry.Mapping is not null) > 1;
            foreach (var entry in group)
            {
                if (ambiguous && entry.Mapping is not null)
                {
                    yield return Diagnostic.Create(_duplicate, entry.Location, entry.Model);
                }

                foreach (var error in entry.Errors)
                {
                    yield return error;
                }
            }
        }
    }
}
