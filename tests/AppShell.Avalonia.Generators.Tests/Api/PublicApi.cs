namespace AppShell.Avalonia.Generators.Tests.Api;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

internal static class PublicApi
{
    private static readonly SymbolDisplayFormat _format = new(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters |
                         SymbolDisplayGenericsOptions.IncludeTypeConstraints |
                         SymbolDisplayGenericsOptions.IncludeVariance,
        memberOptions: SymbolDisplayMemberOptions.IncludeAccessibility | SymbolDisplayMemberOptions.IncludeModifiers |
                       SymbolDisplayMemberOptions.IncludeParameters | SymbolDisplayMemberOptions.IncludeType |
                       SymbolDisplayMemberOptions.IncludeConstantValue | SymbolDisplayMemberOptions.IncludeRef,
        parameterOptions: SymbolDisplayParameterOptions.IncludeType | SymbolDisplayParameterOptions.IncludeName |
                          SymbolDisplayParameterOptions.IncludeDefaultValue |
                          SymbolDisplayParameterOptions.IncludeParamsRefOut |
                          SymbolDisplayParameterOptions.IncludeExtensionThis,
        delegateStyle: SymbolDisplayDelegateStyle.NameAndSignature,
        propertyStyle: SymbolDisplayPropertyStyle.ShowReadWriteDescriptor,
        kindOptions: SymbolDisplayKindOptions.IncludeTypeKeyword,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes |
                              SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers |
                              SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public static string[] Read(string path)
    {
        var library = MetadataReference.CreateFromFile(path);
        // Resolve type forwarders (notably System.Enum and System.MulticastDelegate) from the test runtime.
        var paths = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
        var references = paths.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(item =>
                !string.Equals(Path.GetFileName(item), Path.GetFileName(path), StringComparison.OrdinalIgnoreCase))
            .Select(item => MetadataReference.CreateFromFile(item)).Append(library);
        var compilation = CSharpCompilation.Create("ApiInspection", references: references);
        return Read((IAssemblySymbol)compilation.GetAssemblyOrModuleSymbol(library)!);
    }

    public static string[] Read(IAssemblySymbol assembly)
    {
        var lines = new List<string>();
        Visit(assembly.GlobalNamespace, lines);
        return lines.ToArray();
    }

    private static void Visit(INamespaceOrTypeSymbol owner, List<string> lines)
    {
        foreach (var type in owner.GetTypeMembers().Where(Visible).OrderBy(t => t.MetadataName, StringComparer.Ordinal))
        {
            var bases = type.Interfaces.Where(Visible)
                .Select(i => i.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat))
                .Order(StringComparer.Ordinal).AsEnumerable();
            if (type.TypeKind == TypeKind.Class && type.BaseType is
                    { SpecialType: not SpecialType.System_Object } parent)
            {
                bases = bases.Prepend(parent.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat));
            }
            else if (type.EnumUnderlyingType is { } storage)
            {
                bases = bases.Prepend(storage.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat));
            }

            var inheritance = string.Join(", ", bases);
            lines.Add(SyntaxFacts.GetText(type.DeclaredAccessibility) + " " + TypeModifiers(type) +
                      type.ToDisplayString(_format) +
                      (inheritance.Length == 0 ? "" : " : " + inheritance));
            lines.AddRange(type.GetMembers().Where(IsPublicMember)
                .Select(m => "    " + MemberSignature(m)).Order(StringComparer.Ordinal));
            Visit(type, lines);
        }

        if (owner is INamespaceSymbol space)
        {
            foreach (var child in space.GetNamespaceMembers().OrderBy(n => n.Name, StringComparer.Ordinal))
            {
                Visit(child, lines);
            }
        }
    }

    private static bool IsPublicMember(ISymbol symbol) =>
        Visible(symbol) && symbol is not INamedTypeSymbol &&
        symbol is not IMethodSymbol { AssociatedSymbol: not null } &&
        symbol is not IFieldSymbol { Name: "value__" } &&
        !(symbol.ContainingType.TypeKind == TypeKind.Enum && symbol is IMethodSymbol);

    private static string MemberSignature(ISymbol member)
    {
        var signature = member.ToDisplayString(_format);
        if (member.ContainingType.TypeKind == TypeKind.Interface)
        {
            signature = SyntaxFacts.GetText(member.DeclaredAccessibility) +
                        (member.IsAbstract ? " abstract " : " default ") + signature;
        }

        foreach (var attribute in member.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() ==
                "System.Runtime.CompilerServices.OverloadResolutionPriorityAttribute" &&
                attribute.ConstructorArguments is [{ Value: int priority }])
            {
                return FormattableString.Invariant($"[OverloadResolutionPriority({priority})] {signature}");
            }
        }

        return signature;
    }

    private static string TypeModifiers(INamedTypeSymbol type) => type switch
    {
        { IsStatic: true } => "static ",
        { TypeKind: TypeKind.Class, IsAbstract: true } => "abstract ",
        { TypeKind: TypeKind.Class, IsSealed: true } => "sealed ",
        { TypeKind: TypeKind.Struct, IsReadOnly: true } => "readonly ",
        _ => string.Empty
    };

    // Extension blocks also emit compiler-only marker types. Their callable methods
    // are already present on the declaring class, with the receiver in the signature.
    private static bool Visible(ISymbol symbol) =>
        !symbol.MetadataName.StartsWith('<') &&
        symbol.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected
            or Accessibility.ProtectedOrInternal;
}
