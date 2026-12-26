namespace AppShell.Avalonia.Generators.Emission;

using Analysis;
using Microsoft.CodeAnalysis;

internal static class ViewFactory
{
    private const string ConstructorTitle = "Invalid AppShell view constructor";

    private const string ConstructorMessage =
        "The annotated view '{0}' must have one accessible public constructor, or one selected with ActivatorUtilitiesConstructor, with at most one ViewModel parameter and supported DI parameters. " +
        "The constructor cannot be obsolete with error and must have SetsRequiredMembers when the view has required members.";

    internal static readonly DiagnosticDescriptor InvalidConstructor = new(
        "ASHELL003", ConstructorTitle, ConstructorMessage, "AppShell", DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    internal static bool TryBuild(INamedTypeSymbol view, ITypeSymbol viewModel, Compilation compilation,
        out string factory) =>
        TryBuild(view, viewModel, compilation, out factory, out _);

    internal static bool TryBuild(INamedTypeSymbol view, ITypeSymbol viewModel, Compilation compilation,
        out string factory,
        out bool needsServices)
    {
        var constructors = view.InstanceConstructors
            .Where(constructor => constructor.DeclaredAccessibility == Accessibility.Public).ToArray();
        var marked = constructors.Where(constructor =>
            GeneratorSymbols.HasAttribute(constructor, GeneratorSymbols.ConstructorAttribute)).ToArray();
        var selected = marked.Length == 1
            ? marked[0]
            : marked.Length == 0 && constructors.Length == 1
                ? constructors[0]
                : null;
        return TryBuildConstructor(view, viewModel, selected, compilation, out factory, out needsServices);
    }

    internal static bool TryBuildTemplate(INamedTypeSymbol view, ITypeSymbol viewModel, Compilation compilation,
        out string factory)
    {
        IMethodSymbol? parameterless = null;
        foreach (var constructor in view.InstanceConstructors)
        {
            if (constructor.DeclaredAccessibility != Accessibility.Public)
            {
                continue;
            }

            if (constructor.Parameters.IsEmpty)
            {
                parameterless = constructor;
            }
            else if (constructor.Parameters.Length == 1 &&
                     SymbolEqualityComparer.Default.Equals(constructor.Parameters[0].Type, viewModel) &&
                     TryBuildConstructor(view, viewModel, constructor, compilation, out factory, out _))
            {
                return true;
            }
        }

        return TryBuildConstructor(view, viewModel, parameterless, compilation, out factory, out _);
    }

    private static bool TryBuildConstructor(INamedTypeSymbol view, ITypeSymbol viewModel, IMethodSymbol? selected,
        Compilation compilation, out string factory, out bool needsServices)
    {
        needsServices = false;
        factory = string.Empty;
        if (selected is null || !GeneratorSymbols.CanInvokeConstructor(selected))
        {
            return false;
        }

        var viewModelParameters = 0;
        var arguments = new List<string>();
        foreach (var parameter in selected.Parameters)
        {
            if (parameter.RefKind != RefKind.None ||
                GeneratorSymbols.HasAttribute(parameter, GeneratorSymbols.ServiceKeyAttribute) ||
                parameter.Type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer || parameter.Type.IsRefLikeType)
            {
                return false;
            }

            var keyed = parameter.GetAttributes().FirstOrDefault(attribute =>
                attribute.AttributeClass?.ToDisplayString() == GeneratorSymbols.KeyAttribute);
            if (SymbolEqualityComparer.Default.Equals(parameter.Type, viewModel))
            {
                if (++viewModelParameters > 1 || keyed is not null)
                {
                    return false;
                }

                arguments.Add("viewModel");
            }
            else if (!TryBuildServiceArgument(parameter, keyed, compilation, out var argument))
            {
                return false;
            }
            else
            {
                arguments.Add(argument);
            }
        }

        needsServices = viewModelParameters != selected.Parameters.Length;
        factory = "new " + GeneratorSymbols.TypeName(view) + "(" + string.Join(", ", arguments) + ")";
        if (viewModelParameters == 0)
        {
            factory += " { DataContext = viewModel }";
        }

        return true;
    }

    private static bool TryBuildServiceArgument(IParameterSymbol parameter, AttributeData? keyed,
        Compilation compilation, out string argument)
    {
        argument = string.Empty;
        var typeName = GeneratorSymbols.TypeName(parameter.Type);
        const string ServiceExtensions =
            "global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions";
        const string KeyedExtensions =
            "global::Microsoft.Extensions.DependencyInjection.ServiceProviderKeyedServiceExtensions";

        if (keyed is not null)
        {
            if (keyed.ConstructorArguments.Length != 1 ||
                !ConstantExpression.TryFormatKey(keyed.ConstructorArguments[0], compilation, out var key))
            {
                return false;
            }

            argument = parameter.HasExplicitDefaultValue
                ? KeyedExtensions + ".GetKeyedService(services, typeof(" + typeName + "), " + key + ")"
                : KeyedExtensions + ".GetRequiredKeyedService<" + typeName + ">(services, " + key + ")";
        }
        else
        {
            argument = parameter.HasExplicitDefaultValue
                ? "services.GetService(typeof(" + typeName + "))"
                : ServiceExtensions + ".GetRequiredService<" + typeName + ">(services)";
        }

        if (parameter.HasExplicitDefaultValue)
        {
            var fallback = ConstantExpression.Format(parameter.Type, parameter.ExplicitDefaultValue);
            if (fallback is null)
            {
                return false;
            }

            var patternType = parameter.Type is INamedTypeSymbol named &&
                              named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
                ? GeneratorSymbols.TypeName(named.TypeArguments[0])
                : typeName;
            argument = "(" + argument + " is " + patternType + " value" + parameter.Ordinal
                       + " ? value" + parameter.Ordinal + " : " + fallback + ")";
        }

        return true;
    }
}
