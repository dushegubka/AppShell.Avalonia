namespace AppShell.Avalonia.Generators.Analysis;

using Microsoft.CodeAnalysis;

internal static class ViewModelDataContract
{
    internal static bool TryGet(ITypeSymbol viewModelType, Compilation compilation, string? inputContextType,
        string resultContextType, out INamedTypeSymbol? contract)
    {
        contract = null;
        if (viewModelType is not INamedTypeSymbol viewModel)
        {
            return true;
        }

        var input = inputContextType is null ? null : compilation.GetTypeByMetadataName(inputContextType);
        var result = compilation.GetTypeByMetadataName(resultContextType);
        var hasConstructorWithoutData = false;
        foreach (var constructor in viewModel.InstanceConstructors.Where(static ctor =>
                     ctor.DeclaredAccessibility == Accessibility.Public))
        {
            INamedTypeSymbol? requested = null;
            foreach (var parameter in constructor.Parameters)
            {
                if (parameter.Type is not INamedTypeSymbol type ||
                    (!SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, input) &&
                     !SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, result)))
                {
                    continue;
                }

                if (requested is not null || parameter.RefKind != RefKind.None ||
                    GeneratorSymbols.HasAttribute(parameter, GeneratorSymbols.KeyAttribute) ||
                    GeneratorSymbols.HasAttribute(parameter, GeneratorSymbols.ServiceKeyAttribute))
                {
                    return false;
                }

                requested = type;
            }

            if (requested is null)
            {
                hasConstructorWithoutData = true;
            }
            else if (contract is not null && !SymbolEqualityComparer.IncludeNullability.Equals(contract, requested))
            {
                return false;
            }
            else
            {
                contract = requested;
            }
        }

        return contract is null || (!hasConstructorWithoutData && GeneratorSymbols.IsAccessible(contract, compilation));
    }
}
