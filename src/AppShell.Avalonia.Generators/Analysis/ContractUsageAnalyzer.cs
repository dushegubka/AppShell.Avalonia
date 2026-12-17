namespace AppShell.Avalonia.Generators.Analysis;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

/// <summary>Report mistakes visible at a call site without tracing variables or executing a factory.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ContractUsageAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor _addressAsContent = new("ASHELL022",
        "A page address is not page content", "Pass the address directly to a typed navigation method",
        "AppShell", DiagnosticSeverity.Warning, true);

    private static readonly DiagnosticDescriptor _unregistered = new("ASHELL023",
        "This page address has no registration",
        "Use a generated address or the instance registered with MapWithPageScope",
        "AppShell", DiagnosticSeverity.Warning, true);

    private static readonly DiagnosticDescriptor _replacedCondition = new("ASHELL024",
        "A later While replaces the previous policy", "Combine the conditions in one While predicate",
        "AppShell", DiagnosticSeverity.Warning, true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [_addressAsContent, _unregistered, _replacedCondition];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            var request =
                start.Compilation.GetTypeByMetadataName("AppShell.Avalonia.Navigation.Pages.ShellPageRequest");
            if (request is null)
            {
                return;
            }

            var assembly = request.ContainingAssembly;
            start.RegisterOperationAction(ctx => CheckCreation(ctx, assembly), OperationKind.ObjectCreation);
            start.RegisterOperationAction(ctx => CheckInvocation(ctx, assembly), OperationKind.Invocation);
        });
    }

    private static void CheckCreation(OperationAnalysisContext context, IAssemblySymbol assembly)
    {
        var creation = (IObjectCreationOperation)context.Operation;
        if (creation.Type?.Name is "ShellPageRequest" or "ShellPageContent" &&
            SymbolEqualityComparer.Default.Equals(creation.Type.ContainingAssembly, assembly))
        {
            CheckArguments(context, creation.Arguments, assembly);
        }
    }

    private static void CheckInvocation(OperationAnalysisContext context, IAssemblySymbol assembly)
    {
        var call = (IInvocationOperation)context.Operation;
        var method = call.TargetMethod;
        if (method.Name == "While" && method.ContainingType.Name == "LifecycleOperation" &&
            SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, assembly))
        {
            for (var previous = call.Instance as IInvocationOperation;
                 previous is not null &&
                 SymbolEqualityComparer.Default.Equals(previous.TargetMethod.ContainingType, method.ContainingType);
                 previous = previous.Instance as IInvocationOperation)
            {
                if (previous.TargetMethod.Name == "While")
                {
                    context.ReportDiagnostic(Diagnostic.Create(_replacedCondition, call.Syntax.GetLocation()));
                    break;
                }
            }

            return;
        }

        if (method.Name is "PushAsync" or "ReplaceAsync" or "ReplaceStackAsync" or "PushForResultAsync" or
                "PushViewModelAsync" && SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, assembly))
        {
            CheckArguments(context, call.Arguments, assembly);
        }
    }

    private static void CheckArguments(OperationAnalysisContext context, ImmutableArray<IArgumentOperation> arguments,
        IAssemblySymbol assembly)
    {
        foreach (var argument in arguments)
        {
            if (argument.IsImplicit || argument.Parameter is not { } parameter)
            {
                continue;
            }

            var value = argument.Value;
            while (value is IConversionOperation { OperatorMethod: null } conversion)
            {
                value = conversion.Operand;
            }

            if (value.Type?.Name != "ShellPageTarget" ||
                !SymbolEqualityComparer.Default.Equals(value.Type.ContainingAssembly, assembly))
            {
                continue;
            }

            if (parameter.Type.SpecialType == SpecialType.System_Object &&
                parameter.Name is "content" or "Content" or "viewModel")
            {
                context.ReportDiagnostic(Diagnostic.Create(_addressAsContent, value.Syntax.GetLocation()));
            }
            else if (parameter.Name == "target" &&
                     (value is IObjectCreationOperation ||
                      value is IInvocationOperation { TargetMethod.Name: "ForRegistration" } factory &&
                      SymbolEqualityComparer.Default.Equals(factory.TargetMethod.ContainingType, value.Type)))
            {
                context.ReportDiagnostic(Diagnostic.Create(_unregistered, value.Syntax.GetLocation()));
            }
        }
    }
}
