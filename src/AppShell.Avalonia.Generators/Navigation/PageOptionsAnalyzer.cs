namespace AppShell.Avalonia.Generators.Navigation;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

/// <summary>Check known options at actual navigation calls. Leave dynamic combinations to runtime validation.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PageOptionsAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor _missingKey = new("ASHELL018",
        "A navigation key is required", "Set Key when requesting reuse or duplicate handling",
        "AppShell", DiagnosticSeverity.Warning, true);

    private static readonly DiagnosticDescriptor _resultReuse = new("ASHELL019",
        "Result pages cannot be reused", "A result page needs a distinct stack entry. Remove Reuse.",
        "AppShell", DiagnosticSeverity.Warning, true);

    private static readonly DiagnosticDescriptor _localSection = new("ASHELL020",
        "A region cannot select a section", "Use the window navigator to open a page in a specific section",
        "AppShell", DiagnosticSeverity.Warning, true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [_missingKey, _resultReuse, _localSection];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            var options = start.Compilation.GetTypeByMetadataName("AppShell.Avalonia.Navigation.Pages.PageOptions");
            var contract = start.Compilation.GetTypeByMetadataName("AppShell.Avalonia.Navigation.Contracts.INavigator");
            var region =
                start.Compilation.GetTypeByMetadataName("AppShell.Avalonia.Navigation.Regions.NavigationRegion");
            if (options is not null && contract is not null && region is not null)
            {
                start.RegisterOperationAction(ctx => Check(ctx, options, contract, region), OperationKind.Invocation);
            }
        });
    }

    private static void Check(OperationAnalysisContext context, INamedTypeSymbol options,
        INamedTypeSymbol contract, INamedTypeSymbol region)
    {
        var call = (IInvocationOperation)context.Operation;
        var method = call.TargetMethod;
        var local = SymbolEqualityComparer.Default.Equals(method.ContainingType, region);
        if (!local && !SymbolEqualityComparer.Default.Equals(method.ContainingType, contract))
        {
            return;
        }

        foreach (var argument in call.Arguments)
        {
            if (argument.IsImplicit || !SymbolEqualityComparer.Default.Equals(argument.Parameter?.Type, options))
            {
                continue;
            }

            var location = argument.Syntax.GetLocation();
            var value = argument.Value;
            var reuse = value is IInvocationOperation { TargetMethod.Name: "ReuseExisting" };
            var key = reuse;
            var duplicates = false;
            if (value is IObjectCreationOperation { Initializer: { } initializer })
            {
                foreach (var operation in initializer.Initializers)
                {
                    if (operation is not ISimpleAssignmentOperation
                        {
                            Target: IPropertyReferenceOperation property
                        } assignment)
                    {
                        continue;
                    }

                    var enabled = assignment.Value.ConstantValue is { HasValue: true, Value: int number } &&
                                  number != 0;
                    switch (property.Property.Name)
                    {
                        case "Key":
                            key = assignment.Value.ConstantValue is not { HasValue: true, Value: null };
                            break;
                        case "Reuse":
                            reuse = enabled;
                            break;
                        case "DuplicatePolicy":
                            duplicates = enabled;
                            break;
                        case "Section" when local && assignment.Value.ConstantValue is not
                            { HasValue: true, Value: null }:
                            context.ReportDiagnostic(Diagnostic.Create(_localSection, location));
                            break;
                    }
                }
            }

            if (!key && (reuse || duplicates))
            {
                context.ReportDiagnostic(Diagnostic.Create(_missingKey, location));
            }

            if (reuse && (method.Name == "PushForResultAsync" || method.Name == "PushAsync" && method.Arity == 2))
            {
                context.ReportDiagnostic(Diagnostic.Create(_resultReuse, location));
            }
        }
    }
}
