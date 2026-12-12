namespace AppShell.Avalonia.Generators.DeepLinks;

using Microsoft.CodeAnalysis;

internal static class LinkDiagnostics
{
    internal static readonly DiagnosticDescriptor InvalidPattern = Error("ASHELL010", "Invalid link pattern",
        "Invalid deep link pattern '{0}'");

    internal static readonly DiagnosticDescriptor Conflict = Error("ASHELL011", "Conflicting link patterns",
        "Deep link '{0}' is duplicate or ambiguous with '{1}'");

    internal static readonly DiagnosticDescriptor MissingParameter = Error("ASHELL012", "Unbound link parameter",
        "Link parameter '{0}' must correspond to an input value with compatible optionality");

    internal static readonly DiagnosticDescriptor Incompatible = Error("ASHELL013", "Incompatible link input",
        "Input '{0}' does not match the path constraint or placement");

    internal static readonly DiagnosticDescriptor Constructor = Error("ASHELL014", "Unsupported link input",
        "Input '{0}' requires one accessible constructor and matching readable properties for reverse links");

    internal static readonly DiagnosticDescriptor Converter = Error("ASHELL015", "Missing link converter",
        "Input '{0}' needs IParsable<T> or a matching DeepLinkConverter<TConverter>");

    internal static readonly DiagnosticDescriptor DuplicateKey = Error("ASHELL016", "Duplicate parameter name",
        "Name '{0}' is empty or used more than once in the link input");

    internal static readonly DiagnosticDescriptor Target = Error("ASHELL017", "Invalid link destination",
        "Apply DeepLink to exactly one registered page or form with valid navigation options: '{0}'");

    private static DiagnosticDescriptor Error(string id, string title, string message) =>
        new(id, title, message, "AppShell", DiagnosticSeverity.Error, isEnabledByDefault: true);
}
