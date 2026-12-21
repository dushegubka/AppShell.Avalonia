namespace AppShell.Avalonia.Generators;

using Analysis;
using DeepLinks;
using Emission;
using Navigation;
using Overlays;
using Microsoft.CodeAnalysis;

[Generator(LanguageNames.CSharp)]
public sealed class AppShellPageGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        ApplicationRegistration.Register(context);
        LinkRegistration.CheckUnregistered(context);
        var pages = PageRegistration.Analyze(context);
        var forms = OverlayRegistration.Analyze(context);
        var catalog = pages.Collect().Combine(forms.Collect())
            .Select(static (pair, _) => new RegistrationCatalog(pair.Left, pair.Right));
        var root = ApplicationRegistration.Namespace(context);
        ViewTemplateRegistration.Register(context, root);
        TargetExports.Register(context, catalog, root);
        context.RegisterSourceOutput(catalog.SelectMany(static (value, _) => value.Errors),
            static (output, diagnostic) => output.ReportDiagnostic(diagnostic));

        // Compare value projections before formatting. An edit unrelated to registration leaves emitters cached.
        context.RegisterSourceOutput(
            catalog.Select(static (value, _) => (value.Pages, value.Restoration)).Combine(root),
            static (output, pair) => PageRegistration.Emit(output, pair.Right, pair.Left.Pages, pair.Left.Restoration));
        context.RegisterSourceOutput(catalog.Select(static (value, _) => value.Forms).Combine(root),
            static (output, pair) => OverlayRegistration.Emit(output, pair.Right, pair.Left));
        context.RegisterSourceOutput(
            catalog.Select(static (value, _) => (value.Pages.Links, value.Forms.Links)).Combine(root),
            static (output, pair) => LinkRegistration.Emit(output, pair.Right, pair.Left.Item1, pair.Left.Item2));
    }
}
