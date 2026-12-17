namespace AppShell.Avalonia.Generators.Emission;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class GeneratedSource
{
    private const string Indentation = "    ";
    private const string LineEnding = "\r\n";

    private static readonly SymbolDisplayFormat _dataTypeFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions |
                                  SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    internal static string TypeArguments(INamedTypeSymbol contract) =>
        string.Join(", ", contract.TypeArguments.Select(type => type.ToDisplayString(_dataTypeFormat)));

    internal static void Add(SourceProductionContext output, string source, string mappingMethod,
        string targetsTypeName, string fileName)
    {
        var formattedRoot = CSharpSyntaxTree.ParseText(source, cancellationToken: output.CancellationToken)
            .GetRoot(output.CancellationToken)
            .NormalizeWhitespace(indentation: Indentation, eol: LineEnding);

        var mappings = formattedRoot.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .Where(call => call.Expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax name } &&
                           name.Identifier.ValueText == mappingMethod);
        formattedRoot = formattedRoot.ReplaceNodes(mappings, static (_, call) => WrapMapping(call));
        var targetProperties = formattedRoot.DescendantNodes().OfType<PropertyDeclarationSyntax>()
            .Where(property =>
                property.Parent is ClassDeclarationSyntax type && type.Identifier.ValueText == targetsTypeName);
        var formattedSource = formattedRoot.ReplaceNodes(targetProperties, static (_, property) =>
        {
            var initializer = property.Initializer!;
            var equals = initializer.EqualsToken.WithTrailingTrivia(Continuation(property));
            return property.WithInitializer(initializer.WithEqualsToken(equals));
        }).ToFullString();
        output.AddSource(fileName, formattedSource.TrimEnd('\r', '\n') + LineEnding);
    }

    private static InvocationExpressionSyntax WrapMapping(InvocationExpressionSyntax call)
    {
        var member = (MemberAccessExpressionSyntax)call.Expression;
        var types = ((GenericNameSyntax)member.Name).TypeArgumentList;
        var factory = (ParenthesizedLambdaExpressionSyntax)call.ArgumentList.Arguments.Last().Expression;

        var indentation = SyntaxFactory.Whitespace(Indentation);
        var continuation = Continuation(call);
        var factoryBody = continuation.Add(indentation);

        // NormalizeWhitespace handles block indentation. Add explicit breaks to the lists and expression it keeps inline.
        var breaks = types.Arguments.GetSeparators().ToDictionary(separator => separator, _ => continuation);
        breaks.Add(types.LessThanToken, continuation);
        breaks.Add(call.ArgumentList.OpenParenToken, continuation);
        foreach (var separator in call.ArgumentList.Arguments.GetSeparators())
        {
            breaks.Add(separator, continuation);
        }

        breaks.Add(factory.ArrowToken, factoryBody);

        if (factory.ExpressionBody is ObjectCreationExpressionSyntax
            {
                ArgumentList: { Arguments.Count: > 1 } arguments
            })
        {
            var constructorArgument = factoryBody.Add(indentation);
            breaks.Add(arguments.OpenParenToken, constructorArgument);
            foreach (var separator in arguments.Arguments.GetSeparators())
            {
                breaks.Add(separator, constructorArgument);
            }
        }

        return call.ReplaceTokens(breaks.Keys, (original, token) => token.WithTrailingTrivia(breaks[original]));
    }

    private static SyntaxTriviaList Continuation(SyntaxNode node) =>
        SyntaxFactory.TriviaList(SyntaxFactory.EndOfLine(LineEnding))
            .AddRange(node.GetLeadingTrivia().Where(static trivia => trivia.IsKind(SyntaxKind.WhitespaceTrivia)))
            .Add(SyntaxFactory.Whitespace(Indentation));

    internal static readonly DiagnosticDescriptor InvalidTargetName = new("ASHELL025",
        "Invalid generated target name", "Use a nonempty C# identifier for the generated target name",
        "AppShell", DiagnosticSeverity.Error, isEnabledByDefault: true);

    // Do not emit links to a member suppressed by a name conflict in a different registration.
    internal static IncrementalValueProvider<ImmutableHashSet<string>> Conflicts(
        IncrementalValuesProvider<string?> names, string container) =>
        names.Collect().Select((items, _) =>
        {
            var used = new HashSet<string>(StringComparer.Ordinal);
            var conflicts = ImmutableHashSet.CreateBuilder<string>(StringComparer.Ordinal);
            conflicts.Add(container);
            foreach (var item in items)
            {
                if (item is not null && !used.Add(item))
                {
                    conflicts.Add(item);
                }
            }

            return conflicts.ToImmutable();
        });

    internal static string? TargetName(INamedTypeSymbol view, Compilation compilation, string attribute, string suffix)
    {
        var marker = compilation.GetTypeByMetadataName(attribute);
        var registration = view.GetAttributes().FirstOrDefault(candidate =>
            SymbolEqualityComparer.Default.Equals(candidate.AttributeClass?.OriginalDefinition, marker));
        if (registration is not null)
        {
            foreach (var pair in registration.NamedArguments)
            {
                if (pair.Key == "Name")
                {
                    return pair.Value.Value is string alias && SyntaxFacts.IsValidIdentifier(alias) &&
                           SyntaxFacts.GetKeywordKind(alias) == SyntaxKind.None &&
                           SyntaxFactory.ParseToken(alias).ValueText == alias
                        ? alias
                        : null;
                }
            }
        }

        var name = view.Name;
        if (name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.Ordinal))
        {
            name = name.Substring(0, name.Length - suffix.Length);
        }

        return SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;
    }
}
