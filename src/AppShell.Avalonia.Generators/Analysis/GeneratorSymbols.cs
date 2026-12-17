namespace AppShell.Avalonia.Generators.Analysis;

using Microsoft.CodeAnalysis;

internal static class GeneratorSymbols
{
    internal const string ConstructorAttribute =
        "Microsoft.Extensions.DependencyInjection.ActivatorUtilitiesConstructorAttribute";

    internal const string KeyAttribute = "Microsoft.Extensions.DependencyInjection.FromKeyedServicesAttribute";
    internal const string ServiceKeyAttribute = "Microsoft.Extensions.DependencyInjection.ServiceKeyAttribute";

    internal static bool HasRequiredMembers(INamedTypeSymbol owner)
    {
        for (INamedTypeSymbol? type = owner; type is not null; type = type.BaseType)
        {
            if (type.GetMembers().Any(static member => member is IPropertySymbol { IsRequired: true }
                    or IFieldSymbol { IsRequired: true }))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool IsObsoleteError(IMethodSymbol constructor) =>
        constructor.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.ToDisplayString() == "System.ObsoleteAttribute" &&
            attribute.ConstructorArguments.Length == 2 && attribute.ConstructorArguments[1].Value is true);

    internal static bool IsValidView(INamedTypeSymbol view, ITypeSymbol model, Compilation compilation,
        string baseTypeName)
    {
        if (view.IsAbstract || !IsAccessible(model, compilation))
        {
            return false;
        }

        for (var type = view; type is not null; type = type.ContainingType)
        {
            if (type.Arity != 0 ||
                type.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal
                    or Accessibility.ProtectedOrInternal) ||
                type.IsFileLocal)
            {
                return false;
            }
        }

        var viewBase = compilation.GetTypeByMetadataName(baseTypeName);
        for (var type = view.BaseType; type is not null; type = type.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(type, viewBase))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool IsAccessible(ITypeSymbol type, Compilation compilation)
    {
        if (type is IArrayTypeSymbol array)
        {
            return IsAccessible(array.ElementType, compilation);
        }

        return type is not INamedTypeSymbol named ||
               (!named.IsFileLocal && compilation.IsSymbolAccessibleWithin(named, compilation.Assembly) &&
                (named.ContainingType is null || IsAccessible(named.ContainingType, compilation)) &&
                named.TypeArguments.All(argument => IsAccessible(argument, compilation)));
    }

    internal static bool HasAttribute(ISymbol symbol, string name) =>
        symbol.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == name);

    internal static string TypeName(ITypeSymbol type) =>
        type.TypeKind == TypeKind.Dynamic ? "object" : type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
}
