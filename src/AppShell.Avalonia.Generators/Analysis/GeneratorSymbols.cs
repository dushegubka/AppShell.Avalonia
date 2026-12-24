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

    internal static bool CanInvokeConstructor(IMethodSymbol constructor) =>
        !IsObsoleteError(constructor) &&
        (HasAttribute(constructor, "System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute") ||
         !HasRequiredMembers(constructor.ContainingType));

    internal static bool IsObsoleteError(ISymbol symbol) =>
        symbol.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.ToDisplayString() == "System.ObsoleteAttribute" &&
            attribute.ConstructorArguments.Length == 2 && attribute.ConstructorArguments[1].Value is true);

    internal static INamedTypeSymbol? FindObsoleteType(ITypeSymbol? type)
    {
        if (type is IArrayTypeSymbol array)
        {
            return FindObsoleteType(array.ElementType);
        }

        if (type is not INamedTypeSymbol named)
        {
            return null;
        }

        if (IsObsoleteError(named))
        {
            return named;
        }

        return FindObsoleteType(named.ContainingType) ??
               named.TypeArguments.Select(FindObsoleteType).FirstOrDefault(argument => argument is not null);
    }

    internal static INamedTypeSymbol? FindObsoleteInHierarchy(ITypeSymbol type)
    {
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (FindObsoleteType(current) is { } obsolete)
            {
                return obsolete;
            }
        }

        return null;
    }

    internal static bool IsPublicType(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => IsPublicType(array.ElementType),
        INamedTypeSymbol named => named.DeclaredAccessibility == Accessibility.Public && !named.IsFileLocal &&
                                  (named.ContainingType is null || IsPublicType(named.ContainingType)) &&
                                  named.TypeArguments.All(IsPublicType),
        IDynamicTypeSymbol => true,
        _ => false
    };

    internal static bool IsValidView(INamedTypeSymbol view, ITypeSymbol viewModel, Compilation compilation,
        string baseTypeName)
    {
        if (view.IsAbstract || !IsAccessible(viewModel, compilation))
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
