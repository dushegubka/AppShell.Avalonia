namespace AppShell.Avalonia.Generators.DeepLinks;

using global::AppShell.Avalonia.Navigation.DeepLinks.Routing;
using Analysis;
using Microsoft.CodeAnalysis;

internal sealed class LinkBindingEmitter
{
    private readonly List<Diagnostic> _errors;
    private readonly Location? _location;

    internal LinkBindingEmitter(List<Diagnostic> errors, Location? location)
    {
        _errors = errors;
        _location = location;
    }

    private string? Error(DiagnosticDescriptor diagnostic, string value)
    {
        _errors.Add(Diagnostic.Create(diagnostic, _location, value));
        return null;
    }

    internal string? Build(ITypeSymbol input, LinkPattern pattern)
    {
        var typeName = GeneratorSymbols.TypeName(input);
        var fields = new List<LinkField>();
        var path = pattern.Segments.Where(static part => part.Parameter).ToArray();
        var scalar = LinkField.IsScalar(LinkField.Unwrap(input));
        if (scalar)
        {
            if (path.Length > 1)
            {
                return Error(LinkDiagnostics.MissingParameter, path[1].Value);
            }

            fields.Add(new LinkField(input, path.FirstOrDefault()?.Value ?? "value"));
        }
        else if (input is INamedTypeSymbol inputType && !inputType.IsAbstract)
        {
            var constructors = inputType.InstanceConstructors.Where(static c =>
                c.DeclaredAccessibility == Accessibility.Public && !c.IsImplicitlyDeclared).ToArray();
            if (constructors.Length != 1 || constructors[0].Parameters.Length == 0 ||
                !GeneratorSymbols.CanInvokeConstructor(constructors[0]))
            {
                return Error(LinkDiagnostics.Constructor, typeName);
            }

            var properties = inputType.GetMembers().OfType<IPropertySymbol>()
                .Where(static property => property.GetMethod?.DeclaredAccessibility == Accessibility.Public &&
                                          !property.IsStatic && !property.IsIndexer).ToArray();
            foreach (var parameter in constructors[0].Parameters)
            {
                var property = FindProperty(properties, parameter);
                if (property is null || parameter.RefKind != RefKind.None)
                {
                    return Error(LinkDiagnostics.Constructor, typeName);
                }

                fields.Add(new LinkField(parameter.Type, parameter.Name, parameter, property));
            }
        }
        else
        {
            return Error(LinkDiagnostics.Constructor, typeName);
        }

        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in fields)
        {
            if (string.IsNullOrWhiteSpace(field.Key) || !keys.Add(field.Key))
            {
                return Error(LinkDiagnostics.DuplicateKey, field.Key);
            }

            if (!field.CanConvert())
            {
                return Error(LinkDiagnostics.Converter, field.Key);
            }

            if (field.Key == "#" && (field.IsList || pattern.Fragment != null))
            {
                return Error(LinkDiagnostics.Incompatible, field.Key);
            }
        }

        foreach (var segment in path)
        {
            var field = fields.FirstOrDefault(f => StringComparer.OrdinalIgnoreCase.Equals(f.Key, segment.Value));
            if (field is null || segment.Optional && !field.Optional)
            {
                return Error(LinkDiagnostics.MissingParameter, segment.Value);
            }

            if (!field.Accepts(segment))
            {
                return Error(LinkDiagnostics.Incompatible, segment.Value);
            }
        }

        var arguments = string.Join(", ", fields.Select(static (_, i) => "p" + i));
        var construct = scalar ? "p0" : $"new {typeName}({arguments})";
        var read = string.Join("\n", fields.Select(static (field, i) => field.Read(i)));
        // Write the path backwards so an intermediate default is kept if a later segment is present.
        var writes = new List<string>();
        string? next = null;
        for (var position = path.Length - 1; position >= 0; position--)
        {
            var segment = path[position];
            var index = fields.FindIndex(field => StringComparer.OrdinalIgnoreCase.Equals(field.Key, segment.Value));
            writes.Add(fields[index].Write(index, !segment.Optional, next));
            next = segment.Value;
        }

        for (var index = 0; index < fields.Count; index++)
        {
            if (!path.Any(segment => StringComparer.OrdinalIgnoreCase.Equals(fields[index].Key, segment.Value)))
            {
                writes.Add(fields[index].Write(index, false, null));
            }
        }

        var write = string.Join("\n", writes);
        return $"new global::AppShell.Avalonia.Navigation.DeepLinks.DeepLinkBinding<{typeName}>(" +
               $"static values => {{ {read} return values.IsValid ? {construct} : default!; }}," +
               $"static (values, input) => {{ {write} }})";
    }

    private static IPropertySymbol? FindProperty(IPropertySymbol[] properties, IParameterSymbol parameter)
    {
        IPropertySymbol? match = null;
        var ambiguous = false;
        foreach (var property in properties)
        {
            if (!property.Name.Equals(parameter.Name, StringComparison.OrdinalIgnoreCase) ||
                !SymbolEqualityComparer.Default.Equals(property.Type, parameter.Type))
            {
                continue;
            }

            if (property.Name == parameter.Name)
            {
                return property;
            }

            ambiguous = match is not null;
            match = property;
        }

        return ambiguous ? null : match;
    }
}
