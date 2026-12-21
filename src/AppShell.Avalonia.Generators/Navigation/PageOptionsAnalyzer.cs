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

    private static readonly DiagnosticDescriptor _replacementReuse = new("ASHELL021",
        "Replacing a page cannot reuse a stack entry", "Remove Reuse from replacement options or use PushAsync",
        "AppShell", DiagnosticSeverity.Warning, true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [_missingKey, _resultReuse, _localSection, _replacementReuse];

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
            var results = start.Compilation.GetTypeByMetadataName(
                "AppShell.Avalonia.Navigation.Contracts.IPageResultNavigator");
            var extensions = start.Compilation.GetTypeByMetadataName(
                "AppShell.Avalonia.Navigation.Contracts.PageNavigationExtensions");
            if (options is not null && contract is not null && region is not null)
            {
                start.RegisterOperationAction(ctx => Check(ctx, options, contract, region, results, extensions),
                    OperationKind.Invocation);
            }
        });
    }

    private static void Check(OperationAnalysisContext context, INamedTypeSymbol options,
        INamedTypeSymbol contract, INamedTypeSymbol region, INamedTypeSymbol? results, INamedTypeSymbol? extensions)
    {
        var call = (IInvocationOperation)context.Operation;
        var method = call.TargetMethod;
        if (method.Name is not ("PushAsync" or "PushViewModelAsync" or "PushForResultAsync" or "ReplaceAsync" or
            "ReplaceStackAsync"))
        {
            return;
        }

        var declaringType = method.ContainingType;
        var local = SymbolEqualityComparer.Default.Equals(declaringType, region);
        if (!local && !SymbolEqualityComparer.Default.Equals(declaringType, contract) &&
            !SymbolEqualityComparer.Default.Equals(declaringType, results))
        {
            // Roslyn 4.14 sees the static method. Newer compilers expose the enclosing extension block.
            if (extensions is null || !SymbolEqualityComparer.Default.Equals(declaringType, extensions) &&
                !SymbolEqualityComparer.Default.Equals(declaringType?.ContainingType, extensions))
            {
                return;
            }

            var receiver = call.Instance ??
                           call.Arguments.FirstOrDefault(static arg => arg.Parameter?.Ordinal == 0)?.Value;
            if (receiver is IConversionOperation { IsImplicit: true } conversion)
            {
                receiver = conversion.Operand;
            }

            local = SymbolEqualityComparer.Default.Equals(receiver?.Type, region);
        }

        foreach (var argument in call.Arguments)
        {
            if (argument.IsImplicit || FindOptions(argument, options) is not { } value)
            {
                continue;
            }

            CheckOptions(context, method, value, options, local);
        }
    }

    private static void CheckOptions(OperationAnalysisContext context, IMethodSymbol method, IOperation value,
        INamedTypeSymbol options, bool local)
    {
        var location = value.Syntax.GetLocation();
        bool? reuse = null;
        bool? key = null;
        bool? duplicates = null;
        bool? section = null;

        // Walk from the last assignment to the first. Unknown inputs can supply an inherited key.
        while (value is IWithOperation copy)
        {
            Read(copy.Initializer);
            value = copy.Operand;
        }

        if (value is IObjectCreationOperation creation)
        {
            if (creation.Initializer is { } initializer)
            {
                Read(initializer);
            }

            key ??= false;
        }
        else if (value is IInvocationOperation { TargetMethod.Name: "ReuseExisting" } factory &&
                 SymbolEqualityComparer.Default.Equals(factory.TargetMethod.ContainingType, options))
        {
            reuse ??= true;
        }

        if (local && section == true)
        {
            context.ReportDiagnostic(Diagnostic.Create(_localSection, location));
        }

        if (key == false && (reuse == true || duplicates == true))
        {
            context.ReportDiagnostic(Diagnostic.Create(_missingKey, location));
        }

        if (reuse == true && method.Name is "ReplaceAsync" or "ReplaceStackAsync")
        {
            context.ReportDiagnostic(Diagnostic.Create(_replacementReuse, location));
        }
        else if (reuse == true &&
                 (method.Name == "PushForResultAsync" || method.Name == "PushAsync" && method.Arity == 2))
        {
            context.ReportDiagnostic(Diagnostic.Create(_resultReuse, location));
        }

        void Read(IObjectOrCollectionInitializerOperation initializer)
        {
            foreach (var member in initializer.Initializers)
            {
                if (member is not ISimpleAssignmentOperation
                    {
                        Target: IPropertyReferenceOperation property
                    } assignment)
                {
                    continue;
                }

                var constant = assignment.Value.ConstantValue;
                var enabled = constant is { HasValue: true, Value: int number } && number != 0;
                switch (property.Property.Name)
                {
                    case "Key":
                        key ??= constant is not { HasValue: true, Value: null };
                        break;
                    case "Reuse":
                        reuse ??= enabled;
                        break;
                    case "DuplicatePolicy":
                        duplicates ??= enabled;
                        break;
                    case "Section":
                        // A nullable source may be empty at runtime, even when it overrides a known section.
                        section ??= assignment.Value is IConversionOperation
                        {
                            Conversion.IsNullable: true,
                            Operand.Type:
                            { IsValueType: true, OriginalDefinition.SpecialType: not SpecialType.System_Nullable_T }
                        } or IObjectCreationOperation { Arguments.Length: 1 };
                        break;
                }
            }
        }
    }

    private static IOperation? FindOptions(IArgumentOperation argument, INamedTypeSymbol options)
    {
        if (SymbolEqualityComparer.Default.Equals(argument.Parameter?.Type, options))
        {
            return argument.Value;
        }

        if (argument.Parameter?.Type.Name == "ShellPageRequest" &&
            argument.Value is IObjectCreationOperation { Initializer: { } request })
        {
            foreach (var member in request.Initializers)
            {
                if (member is ISimpleAssignmentOperation
                    {
                        Target: IPropertyReferenceOperation { Property.Name: "Options" }
                    } assignment)
                {
                    return assignment.Value;
                }
            }
        }

        return null;
    }
}
