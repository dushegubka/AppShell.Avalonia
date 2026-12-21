namespace AppShell.Avalonia.Generators.DeepLinks;

using global::AppShell.Avalonia.Navigation.DeepLinks.Routing;
using Analysis;
using Emission;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

internal sealed class LinkField
{
    private const string Links = "AppShell.Avalonia.Navigation.DeepLinks.";

    private static readonly SymbolDisplayFormat _nullableFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions |
                                  SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    private readonly ITypeSymbol _type;
    private readonly ITypeSymbol _element;
    private readonly ITypeSymbol? _converter;
    private readonly string? _defaultValue;
    private readonly bool _rejectNull;
    private readonly string? _property;

    internal LinkField(ITypeSymbol type, string key, IParameterSymbol? parameter = null,
        IPropertySymbol? property = null)
    {
        _type = type;
        _property = property?.Name;
        var attributes = (parameter?.GetAttributes() ?? []).Concat(property?.GetAttributes() ?? []).ToArray();
        Key = attributes
            .FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == Links + "DeepLinkParameterAttribute")
            ?.ConstructorArguments[0].Value as string ?? key;
        _converter = attributes.Select(a => a.AttributeClass).FirstOrDefault(t =>
                t?.MetadataName == "DeepLinkConverterAttribute`1" &&
                t.ContainingNamespace.ToDisplayString() + "." == Links)
            ?.TypeArguments[0];
        if (type is IArrayTypeSymbol { Rank: 1 } array)
        {
            IsList = true;
            _element = array.ElementType;
        }
        else if (type is INamedTypeSymbol { Arity: 1 } named &&
                 named.OriginalDefinition.ToDisplayString() is "System.Collections.Generic.IReadOnlyList<T>"
                     or "System.Collections.Generic.IEnumerable<T>"
                     or "System.Collections.Generic.IReadOnlyCollection<T>"
                     or "System.Collections.Generic.List<T>" or "System.Collections.Generic.IList<T>"
                     or "System.Collections.Generic.ICollection<T>")
        {
            IsList = true;
            IsMutable = named.Name is "List" or "IList" or "ICollection";
            _element = named.TypeArguments[0];
        }
        else
        {
            _element = Unwrap(type);
        }

        if (parameter?.HasExplicitDefaultValue == true)
        {
            _defaultValue = ConstantExpression.Format(type, parameter.ExplicitDefaultValue);
            // Omitting a null would silently turn it into the constructor's non-null default.
            _rejectNull = parameter.ExplicitDefaultValue is not null &&
                          (type.IsReferenceType || !SymbolEqualityComparer.Default.Equals(type, Unwrap(type)));
        }
        else if (type.NullableAnnotation == NullableAnnotation.Annotated ||
                 !SymbolEqualityComparer.Default.Equals(type, Unwrap(type)))
        {
            _defaultValue = "default";
        }
    }

    internal string Key { get; }
    internal bool IsList { get; }
    private bool IsMutable { get; }
    internal bool Optional => _defaultValue is not null;

    internal static ITypeSymbol Unwrap(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : type;

    private static bool IsUri(ITypeSymbol type) => GeneratorSymbols.TypeName(type) == "global::System.Uri";

    internal static bool IsScalar(ITypeSymbol type) =>
        IsUri(type) ||
        type.TypeKind == TypeKind.Enum || type.AllInterfaces.Any(i =>
            i.MetadataName == "IParsable`1" && i.ContainingNamespace.ToDisplayString() == "System" &&
            SymbolEqualityComparer.Default.Equals(i.TypeArguments[0], type));

    internal bool CanConvert() => _converter is null
        ? IsScalar(_element)
        : _converter.AllInterfaces.Any(i => i.MetadataName == "IDeepLinkConverter`1" &&
                                            i.ContainingNamespace.ToDisplayString() + "." == Links &&
                                            SymbolEqualityComparer.Default.Equals(i.TypeArguments[0], _element));

    internal bool Accepts(LinkSegment segment)
    {
        if (IsList || segment.Tail && _element.SpecialType != SpecialType.System_String)
        {
            return false;
        }

        return segment.Constraint switch
        {
            LinkConstraint.None => true,
            LinkConstraint.Int => _element.SpecialType == SpecialType.System_Int32,
            LinkConstraint.Long => _element.SpecialType == SpecialType.System_Int64,
            LinkConstraint.Bool => _element.SpecialType == SpecialType.System_Boolean,
            LinkConstraint.Decimal => _element.SpecialType == SpecialType.System_Decimal,
            LinkConstraint.Guid => _element.ToDisplayString() == "System.Guid",
            LinkConstraint.Date => _element.ToDisplayString() == "System.DateOnly",
            _ => false
        };
    }

    private string Literal => SymbolDisplay.FormatLiteral(Key, true);

    private string TypeArguments => _converter is null
        ? GeneratorSymbols.TypeName(_element)
        : _element.ToDisplayString(_nullableFormat) + ", " + GeneratorSymbols.TypeName(_converter);

    internal string Read(int index)
    {
        var method = _element.TypeKind == TypeKind.Enum && _converter is null ? "GetEnum" : "Get";
        var expression = $"values.{method}{(IsList ? "Array" : "")}<{TypeArguments}>({Literal})";
        if (IsUri(_element) && _converter is null)
        {
            expression = $"values.GetUri{(IsList ? "Array" : "")}({Literal})";
        }

        if (IsMutable)
        {
            expression =
                $"new global::System.Collections.Generic.List<{GeneratorSymbols.TypeName(_element)}>({expression})";
        }

        if (_defaultValue is not null)
        {
            expression = $"values.Has({Literal}) ? {expression} : {_defaultValue}";
        }

        var type = _type.ToDisplayString(_nullableFormat);
        return $"{type} p{index} = {expression};";
    }

    internal string Write(int index, bool requiredPath, string? next)
    {
        var member = _property is null ? "input" : "input.@" + _property;
        if (_rejectNull)
        {
            member = $"({member} ?? throw new global::System.ArgumentNullException({Literal}))";
        }

        var variable = "v" + index;
        var value = IsList ? "item" : variable;
        var statement = $"values.Set<{TypeArguments}>({Literal}, {value});";
        if (IsList)
        {
            if (_converter is null && _element.IsReferenceType)
            {
                statement = $"global::System.ArgumentNullException.ThrowIfNull(item, {Literal}); {statement}";
            }

            statement = $"bool any = false; foreach (var item in {variable}) {{ any = true; {statement} }}" +
                        $"if (!any) {{ values.SetEmptyList({Literal}); }}";
        }

        var keep = next is null ? string.Empty : $"values.Has({SymbolDisplay.FormatLiteral(next, true)}) || ";
        var condition = requiredPath || _defaultValue is null || IsList
            ? ""
            : $" && ({keep}!global::System.Collections.Generic.EqualityComparer<{GeneratorSymbols.TypeName(_type)}>.Default.Equals({variable}, {_defaultValue}))";
        return $"if ({member} is {{ }} {variable}{condition}) {{ {statement} }}";
    }
}
