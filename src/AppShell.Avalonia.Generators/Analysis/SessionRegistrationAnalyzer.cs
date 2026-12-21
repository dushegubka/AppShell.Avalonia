namespace AppShell.Avalonia.Generators.Analysis;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SessionRegistrationAnalyzer : DiagnosticAnalyzer
{
    private const string ReplacementTitle = "The later registration replaces AppShell's session";

    private const string ReplacementMessage =
        "Configure the session through AppShell or register a scoped AppShellSession factory before AppShell";

    private const string GeneratedRegistrationPath =
        "AppShell.Avalonia.Generators.AppShellPageGenerator/AppShellRegistration.g.cs";

    private static readonly DiagnosticDescriptor _lateReplacement = new("ASHELL043",
        ReplacementTitle, ReplacementMessage, "AppShell", DiagnosticSeverity.Warning, true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [_lateReplacement];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            var compilation = start.Compilation;
            var session = compilation.GetTypeByMetadataName("AppShell.Avalonia.Navigation.Session.AppShellSession");
            var registrations = compilation.GetTypeByMetadataName(
                "AppShell.Avalonia.Navigation.Registration.AppShellServiceCollectionExtensions");
            var services = compilation.GetTypeByMetadataName(
                "Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions");
            if (session is null || registrations is null || services is null)
            {
                return;
            }

            var generated =
                compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.AppShellRegistration");
            if (generated?.DeclaringSyntaxReferences.Any(static declaration =>
                    declaration.SyntaxTree.FilePath.Replace('\\', '/').EndsWith(
                        GeneratedRegistrationPath, StringComparison.Ordinal)) != true)
            {
                generated = null;
            }

            start.RegisterOperationAction(ctx => Check(ctx, session, registrations, services, generated),
                OperationKind.Invocation);
        });
    }

    private static void Check(OperationAnalysisContext context, INamedTypeSymbol session,
        INamedTypeSymbol registrations, INamedTypeSymbol services, INamedTypeSymbol? generated)
    {
        var call = (IInvocationOperation)context.Operation;
        var method = call.TargetMethod;
        var comparer = SymbolEqualityComparer.Default;
        if (method.Name is not ("AddScoped" or "AddSingleton" or "AddTransient") ||
            method.TypeArguments.IsEmpty ||
            !comparer.Equals(method.ContainingType, services) ||
            !comparer.Equals(method.TypeArguments[0], session))
        {
            return;
        }

        var receiver = Receiver(call);
        if (receiver is IInvocationOperation initial && IsRegistration(initial, registrations, generated) ||
            IsAdjacentRegistration(call, receiver, registrations, generated))
        {
            context.ReportDiagnostic(Diagnostic.Create(_lateReplacement, call.Syntax.GetLocation()));
        }
    }

    private static bool IsAdjacentRegistration(IInvocationOperation call, IOperation? receiver,
        INamedTypeSymbol registrations, INamedTypeSymbol? generated)
    {
        var symbol = ReceiverSymbol(receiver);
        if (symbol is null ||
            call.Parent is not IExpressionStatementOperation { Parent: IBlockOperation block } statement)
        {
            return false;
        }

        var index = block.Operations.IndexOf(statement);
        if (index <= 0 ||
            block.Operations[index - 1] is not IExpressionStatementOperation
            {
                Operation: IInvocationOperation initial
            } ||
            !IsRegistration(initial, registrations, generated))
        {
            return false;
        }

        // A callback can reassign a captured receiver. AddAppShell also runs its callback after registration.
        var configuresBeforeRegistration = initial.TargetMethod.Name == "AddAppShellSession";
        foreach (var argument in initial.Arguments)
        {
            if (argument.Parameter?.Type.TypeKind == TypeKind.Delegate && !argument.IsImplicit &&
                argument.Value.ConstantValue is not { HasValue: true, Value: null } &&
                (!configuresBeforeRegistration || !IsStaticCallback(argument.Value)))
            {
                return false;
            }
        }

        return SymbolEqualityComparer.Default.Equals(symbol, ReceiverSymbol(Receiver(initial)));
    }

    private static bool IsStaticCallback(IOperation value) => value is IDelegateCreationOperation
    {
        Target: IAnonymousFunctionOperation { Symbol.IsStatic: true }
        or IMethodReferenceOperation { Method.IsStatic: true, Instance: null }
    };

    private static bool IsRegistration(IInvocationOperation call, INamedTypeSymbol registrations,
        INamedTypeSymbol? generated)
    {
        var method = call.TargetMethod;
        var comparer = SymbolEqualityComparer.Default;
        return method.Name switch
        {
            "AddAppShellSession" => comparer.Equals(method.ContainingType, registrations),
            "AddAppShell" => generated is not null && comparer.Equals(method.ContainingType, generated),
            _ => false
        };
    }

    private static IOperation? Receiver(IInvocationOperation extension)
    {
        var receiver = extension.Instance ??
                       extension.Arguments.FirstOrDefault(static argument => argument.Parameter?.Ordinal == 0)?.Value;
        return receiver is IConversionOperation { IsImplicit: true } conversion &&
               (conversion.Conversion.IsIdentity || conversion.Conversion.IsReference)
            ? conversion.Operand
            : receiver;
    }

    private static ISymbol? ReceiverSymbol(IOperation? receiver) => receiver switch
    {
        ILocalReferenceOperation { Local.RefKind: RefKind.None } local => local.Local,
        IParameterReferenceOperation { Parameter.RefKind: RefKind.None } parameter => parameter.Parameter,
        _ => null
    };
}
