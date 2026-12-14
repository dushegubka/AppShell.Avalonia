namespace AppShell.Avalonia.Generators.Navigation;

using Analysis;
using Microsoft.CodeAnalysis;

/// <summary>Only generate direct construction when every dependency is known at compile time.</summary>
internal static class RegionFactory
{
    private static bool HasRequiredMembers(INamedTypeSymbol model)
    {
        for (INamedTypeSymbol? type = model; type is not null; type = type.BaseType)
        {
            if (type.GetMembers().Any(static member => member is IPropertySymbol { IsRequired: true }
                    or IFieldSymbol { IsRequired: true }))
            {
                return true;
            }
        }

        return false;
    }

    internal static string Target(PageCandidate candidate, INamedTypeSymbol? contract, string targetType,
        string? pageFactory)
    {
        var name = GeneratorSymbols.TypeName(candidate.Model);
        var registration = "new(typeof(" + name + "))";
        if (candidate.Model is not INamedTypeSymbol { IsAbstract: false, TypeKind: TypeKind.Class } model ||
            pageFactory is null || HasRequiredMembers(model))
        {
            return registration;
        }

        var navigation = candidate.Compilation.GetTypeByMetadataName(
            "AppShell.Avalonia.Navigation.Contracts.INavigator");
        var constructors = model.InstanceConstructors.Where(static c =>
            c.DeclaredAccessibility == Accessibility.Public).ToArray();
        if (constructors.Length != 1 || navigation is null ||
            GeneratorSymbols.HasAttribute(constructors[0], "System.ObsoleteAttribute"))
        {
            return registration;
        }

        var arguments = new List<string>();
        foreach (var parameter in constructors[0].Parameters)
        {
            if (parameter.RefKind != RefKind.None ||
                GeneratorSymbols.HasAttribute(parameter, GeneratorSymbols.KeyAttribute))
            {
                return registration;
            }

            if (SymbolEqualityComparer.Default.Equals(parameter.Type, contract))
            {
                arguments.Add("data");
            }
            else if (SymbolEqualityComparer.Default.Equals(parameter.Type, navigation))
            {
                arguments.Add("navigation");
            }
            else
            {
                return registration;
            }
        }

        var parameters = contract is null ? "navigation" : "(navigation, data)";
        return targetType + ".Create<" + name + ">(static " + parameters + " => new " + name +
               "(" + string.Join(", ", arguments) + "), static model => " + pageFactory + ")";
    }
}
