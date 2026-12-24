namespace AppShell.Avalonia.Generators.Analysis;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ContractSafetyAnalyzer : DiagnosticAnalyzer
{
    private const string AsyncVoidTitle = "Asynchronous navigation handlers need an asynchronous subscription";

    private const string AsyncVoidMessage =
        "Use the Task-returning Subscribe handler with two parameters and specify concurrency and execution";

    private const string IncompatibleStateTitle = "The page ViewModel does not support the requested restoration state";

    private const string IncompatibleStateMessage =
        "Page ViewModel '{0}' must implement '{1}' to use this restoration state type";

    private const string InvalidToastPolicyTitle = "Invalid toast stack policy";

    private const string InvalidToastPolicyMessage =
        "Toast stack policy '{0}' must implement exactly one of IToastOrderPolicy and IToastPlanPolicy";

    private static readonly DiagnosticDescriptor _asyncVoid = new("ASHELL040",
        AsyncVoidTitle, AsyncVoidMessage,
        "AppShell", DiagnosticSeverity.Warning, true);

    private static readonly DiagnosticDescriptor _incompatibleState = new("ASHELL041",
        IncompatibleStateTitle, IncompatibleStateMessage,
        "AppShell", DiagnosticSeverity.Warning, true);

    private static readonly DiagnosticDescriptor _invalidToastPolicy = new("ASHELL042",
        InvalidToastPolicyTitle, InvalidToastPolicyMessage,
        "AppShell", DiagnosticSeverity.Warning, true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [_asyncVoid, _incompatibleState, _invalidToastPolicy];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(static start =>
        {
            var compilation = start.Compilation;
            var events = compilation.GetTypeByMetadataName("AppShell.Avalonia.Navigation.Events.INavigationEvents");
            var extensions =
                compilation.GetTypeByMetadataName("AppShell.Avalonia.Navigation.Events.NavigationEventExtensions");
            var action = compilation.GetTypeByMetadataName("System.Action`1");
            var asyncStateMachine =
                compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.AsyncStateMachineAttribute");
            if (events is not null && action is not null)
            {
                start.RegisterOperationAction(
                    ctx => CheckSubscription(ctx, events, extensions, action, asyncStateMachine),
                    OperationKind.Invocation);
            }

            var target = compilation.GetTypeByMetadataName("AppShell.Avalonia.Navigation.Registration.ShellPageTarget");
            var inputTarget =
                compilation.GetTypeByMetadataName("AppShell.Avalonia.Navigation.Registration.ShellPageTarget`1");
            var restorable = compilation.GetTypeByMetadataName("AppShell.Avalonia.Navigation.State.IRestorable`1");
            if (target is not null && inputTarget is not null && restorable is not null)
            {
                start.RegisterOperationAction(ctx => CheckRestoration(ctx, target, inputTarget, restorable),
                    OperationKind.Invocation);
            }

            var marker = compilation.GetTypeByMetadataName("AppShell.Avalonia.Overlays.Toasts.Stack.IToastStackPolicy");
            var order = compilation.GetTypeByMetadataName("AppShell.Avalonia.Overlays.Toasts.Stack.IToastOrderPolicy");
            var plan = compilation.GetTypeByMetadataName("AppShell.Avalonia.Overlays.Toasts.Plans.IToastPlanPolicy");
            if (marker is not null && order is not null && plan is not null)
            {
                start.RegisterSymbolAction(ctx => CheckToastPolicy(ctx, marker, order, plan), SymbolKind.NamedType);
            }
        });
    }

    private static void CheckSubscription(OperationAnalysisContext context, INamedTypeSymbol events,
        INamedTypeSymbol? extensions, INamedTypeSymbol action, INamedTypeSymbol? asyncStateMachine)
    {
        var call = (IInvocationOperation)context.Operation;
        var method = call.TargetMethod;
        var declaringType = method.ContainingType;
        var comparer = SymbolEqualityComparer.Default;
        if (method.Name != "Subscribe" ||
            !comparer.Equals(declaringType, events) &&
            (extensions is null || !comparer.Equals(declaringType, extensions) &&
                !comparer.Equals(declaringType?.ContainingType, extensions)))
        {
            return;
        }

        foreach (var argument in call.Arguments)
        {
            if (!comparer.Equals(argument.Parameter?.Type.OriginalDefinition, action))
            {
                continue;
            }

            var value = argument.Value;
            while (value is IConversionOperation { OperatorMethod: null } conversion)
            {
                value = conversion.Operand;
            }

            if (value is not IDelegateCreationOperation creation)
            {
                continue;
            }

            var handler = creation.Target switch
            {
                IAnonymousFunctionOperation anonymous => anonymous.Symbol,
                IMethodReferenceOperation reference => reference.Method,
                _ => null
            };

            if (handler is { ReturnsVoid: true } &&
                (handler.IsAsync || asyncStateMachine is not null && handler.GetAttributes()
                    .Any(attribute => comparer.Equals(attribute.AttributeClass, asyncStateMachine))))
            {
                context.ReportDiagnostic(Diagnostic.Create(_asyncVoid, creation.Target.Syntax.GetLocation()));
            }
        }
    }

    private static void CheckRestoration(OperationAnalysisContext context, INamedTypeSymbol target,
        INamedTypeSymbol inputTarget, INamedTypeSymbol restorable)
    {
        var call = (IInvocationOperation)context.Operation;
        var method = call.TargetMethod;
        var declaringType = method.ContainingType.OriginalDefinition;
        var comparer = SymbolEqualityComparer.Default;
        if (method.Name != "WithRestoration" || method.TypeArguments.Length != 1 ||
            !comparer.Equals(declaringType, target) && !comparer.Equals(declaringType, inputTarget))
        {
            return;
        }

        var receiver = call.Instance as IInvocationOperation;
        while (receiver is { TargetMethod.Name: "WithRestoration" } &&
               comparer.Equals(receiver.TargetMethod.ContainingType, method.ContainingType))
        {
            receiver = receiver.Instance as IInvocationOperation;
        }

        if (receiver is not { TargetMethod: { IsStatic: true, Name: "ForRegistration" or "Create" } factory } ||
            factory.TypeArguments.Length != 1 ||
            !comparer.Equals(factory.ContainingType, method.ContainingType))
        {
            return;
        }

        var viewModel = factory.TypeArguments[0];
        var state = method.TypeArguments[0];
        if (!IsKnownType(viewModel) || !IsKnownType(state))
        {
            return;
        }

        var expected = restorable.Construct(state);
        if (!comparer.Equals(viewModel, expected) && !viewModel.AllInterfaces.Contains(expected, comparer))
        {
            context.ReportDiagnostic(Diagnostic.Create(_incompatibleState, call.Syntax.GetLocation(),
                viewModel.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
                expected.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)));
        }
    }

    private static bool IsKnownType(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => IsKnownType(array.ElementType),
        INamedTypeSymbol { TypeKind: not TypeKind.Error } named =>
            named.TypeArguments.All(IsKnownType) && (named.ContainingType is null || IsKnownType(named.ContainingType)),
        _ => false
    };

    private static void CheckToastPolicy(SymbolAnalysisContext context, INamedTypeSymbol marker,
        INamedTypeSymbol order, INamedTypeSymbol plan)
    {
        var policy = (INamedTypeSymbol)context.Symbol;
        var comparer = SymbolEqualityComparer.Default;
        var interfaces = policy.AllInterfaces;
        if (policy.TypeKind is not (TypeKind.Class or TypeKind.Struct) || !interfaces.Contains(marker, comparer))
        {
            return;
        }

        var hasOrder = interfaces.Contains(order, comparer);
        var hasPlan = interfaces.Contains(plan, comparer);
        if (hasOrder == hasPlan && (!policy.IsAbstract || hasOrder))
        {
            var location = policy.Locations.FirstOrDefault(static location => location.IsInSource);
            context.ReportDiagnostic(Diagnostic.Create(_invalidToastPolicy, location, policy.Name));
        }
    }
}
