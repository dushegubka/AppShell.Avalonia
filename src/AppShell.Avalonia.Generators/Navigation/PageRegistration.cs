namespace AppShell.Avalonia.Generators.Navigation;

using Analysis;
using DeepLinks;
using Emission;
using Microsoft.CodeAnalysis;

internal static class PageRegistration
{
    internal const string PageAttribute = "AppShell.Avalonia.Navigation.Registration.AppShellPageAttribute`1";
    private const string PageType = "Avalonia.Controls.Page";
    private const string InputContextType = "AppShell.Avalonia.Navigation.Pages.PageContext`1";
    private const string ResultContextType = "AppShell.Avalonia.Navigation.Pages.PageContext`2";
    internal const string TargetsTypeName = "AppShellPages";
    private const string TargetType = "global::AppShell.Avalonia.Navigation.Registration.ShellPageTarget";
    private const string Category = "AppShell";
    private const string MapMethodName = "MapWithPageScope";
    private const string InvalidPageTitle = "Invalid AppShell page";

    private const string InvalidPageMessage =
        "The annotated type '{0}' must be an accessible, concrete, non-generic Avalonia Page with an accessible ViewModel";

    private const string DuplicateTitle = "Duplicate AppShell page";
    private const string DuplicateMessage = "More than one page maps to the ViewModel '{0}'";

    private static readonly DiagnosticDescriptor _invalidPage = new(
        "ASHELL001", InvalidPageTitle, InvalidPageMessage, Category, DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor DuplicateMapping = new(
        "ASHELL002", DuplicateTitle, DuplicateMessage, Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor _invalidDataContract = new(
        "ASHELL005", "Invalid page data contract",
        "Public constructors of '{0}' must all request the same single PageContext when navigation data is used",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor DuplicateTarget = new(
        "ASHELL006", "Duplicate generated page target",
        "The generated page target name '{0}' conflicts with another page target or its containing type",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true);

    internal static IncrementalValuesProvider<ViewRegistration> Analyze(
        IncrementalGeneratorInitializationContext context) =>
        context.SyntaxProvider.ForAttributeWithMetadataName(PageAttribute, static (_, _) => true, AnalyzeView);

    private static ViewRegistration AnalyzeView(GeneratorAttributeSyntaxContext target, CancellationToken token)
    {
        var page = (INamedTypeSymbol)target.TargetSymbol;
        var attribute = target.Attributes[0];
        var viewModel = attribute.AttributeClass!.TypeArguments[0];
        var compilation = target.SemanticModel.Compilation;
        var location = attribute.ApplicationSyntaxReference?.GetSyntax(token).GetLocation() ??
                       target.TargetNode.GetLocation();
        var viewType = GeneratorSymbols.TypeName(page);
        var viewModelType = GeneratorSymbols.TypeName(viewModel);
        var name = GeneratedSource.TargetName(page, compilation, PageAttribute, "Page");
        var entry = new ViewRegistration(viewType, viewModelType, name, location);

        if (entry.RejectObsoleteType(GeneratorSymbols.FindObsoleteInHierarchy(page) ??
                                     GeneratorSymbols.FindObsoleteInHierarchy(viewModel)))
        {
            return entry;
        }

        if (!GeneratorSymbols.IsValidView(page, viewModel, compilation, PageType))
        {
            return entry.Fail(_invalidPage, viewType);
        }

        if (!ViewFactory.TryBuild(page, viewModel, compilation, out var factory, out var needsServices))
        {
            return entry.Fail(ViewFactory.InvalidConstructor, viewType);
        }

        if (!ViewModelDataContract.TryGet(viewModel, compilation, InputContextType, ResultContextType,
                out var contract))
        {
            return entry.Fail(_invalidDataContract, viewModelType);
        }

        if (entry.RejectObsoleteType(GeneratorSymbols.FindObsoleteType(contract)))
        {
            return entry;
        }

        if (name is null)
        {
            return entry.Fail(GeneratedSource.InvalidTargetName);
        }

        var dataTypes = contract is null ? null : GeneratedSource.TypeArguments(contract);
        var targetType = dataTypes is null ? TargetType : TargetType + "<" + dataTypes + ">";
        var initializer =
            RegionFactory.Target(viewModel, compilation, contract, targetType, needsServices ? null : factory);
        initializer += PageRestoration.Configure(entry, attribute, viewModel, contract, compilation);
        var data = dataTypes is null ? string.Empty : ", " + dataTypes;
        entry.Target = $"internal static {targetType} {name} {{ get; }} = {initializer};";
        entry.Mapping = $"pages.{MapMethodName}<{viewModelType}, {viewType}{data}>({TargetsTypeName}.{name}, " +
                        $"static (services, viewModel) => {factory});";
        TargetExports.Read(entry, attribute, contract, targetType);
        LinkRegistration.Read(entry, page, contract, false, token);
        return entry;
    }

    internal static void Emit(SourceProductionContext output, string rootNamespace,
        (string Mappings, string Targets, string Links) registrations, string restoration)
    {
        var registerRestoration = restoration.Length == 0
            ? string.Empty
            : $$"""
                internal static void RegisterRestorablePages(
                    this global::AppShell.Avalonia.Navigation.Session.AppShellSession session)
                {
                    {{restoration}}
                }
                """;
        var registerLinks = registrations.Links.Length > 0
            ? "global::AppShell.Avalonia.Navigation.DeepLinks.DeepLinkExtensions.AddAppShellLinks(services, AppShellGeneratedLinks.Pages);"
            : string.Empty;
        var targets = registrations.Targets.Length == 0
            ? string.Empty
            : $"internal static class {TargetsTypeName} {{ {registrations.Targets} }}";
        var source = $$"""
                       // <auto-generated/>
                       #nullable enable
                       namespace {{rootNamespace}};
                       using global::Microsoft.Extensions.DependencyInjection;
                       internal static class AppShellGeneratedServiceCollectionExtensions
                       {
                           {{registerRestoration}}
                           internal static IServiceCollection RegisterPages(IServiceCollection services)
                           {
                               {{registerLinks}}
                               return global::AppShell.Avalonia.Navigation.Registration.AppShellServiceCollectionExtensions.AddAppShellSession(
                                   services, static pages => { {{registrations.Mappings}} });
                           }
                       }
                       {{targets}}
                       """;
        GeneratedSource.Add(output, source, MapMethodName, TargetsTypeName, "AppShellPages.g.cs");
    }
}
