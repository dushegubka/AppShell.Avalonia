namespace AppShell.Avalonia.Generators.Tests.Api;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public sealed class PublicApiTests
{
    private const string Baseline = "PublicApi.txt";
    private const string Actual = "PublicApi.actual.txt";

    private const string Difference =
        "Review the public contract before updating {0}. Removed or changed: {1}. Added or changed: {2}. Candidate: {3}.";

    [Fact]
    public void Library_PublicContract_MatchesReviewedBaseline()
    {
        // Arrange
        using var stream = typeof(PublicApiTests).Assembly.GetManifestResourceStream(Baseline)!;
        using var reader = new StreamReader(stream);
        var expected = reader.ReadToEnd().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

        // Act
        var actual = PublicApi.Read(typeof(INavigator).Assembly.Location);

        // Assert
        var matches = expected.SequenceEqual(actual, StringComparer.Ordinal);
        var path = Path.Combine(AppContext.BaseDirectory, Actual);
        if (!matches)
        {
            File.WriteAllLines(path, actual);
        }

        var removed = string.Join(Environment.NewLine, expected.Except(actual).Take(5));
        var added = string.Join(Environment.NewLine, actual.Except(expected).Take(5));
        matches.Should().BeTrue(Difference, Baseline, removed, added, path);
    }

    [Fact]
    public void Metadata_IncludesKnownEnumDelegateAndStaticApi_ExcludesInternalContracts()
    {
        // Arrange
        var path = typeof(INavigator).Assembly.Location;

        // Act
        var lines = PublicApi.Read(path);

        // Assert
        lines.Should().Contain(line => line.Contains("enum AppShell.Avalonia.Navigation.Contracts.NavigationResult"));
        lines.Should().Contain(line => line.Contains("delegate bool AppShell.Avalonia.Lifecycle.LifecyclePolicy("));
        lines.Should().Contain(line =>
            line.Contains("static class AppShell.Avalonia.Navigation.Contracts.PageNavigationExtensions"));
        lines.Should().NotContain(line => line.Contains(".IReplayTarget") || line.Contains(".INavigationMenu"));
        lines.Should().NotContain(line => line.Contains("<G>$") || line.Contains("<Clone>$"));
        lines.Should().Contain(line => line.Contains("OverloadResolutionPriority(-1)") && line.Contains("PushAsync("));
        lines.Should().Contain(line =>
            line.Contains("PushAsync(this AppShell.Avalonia.Navigation.Contracts.IPageNavigator"));
    }

    [Fact]
    public void Signatures_NestedTypeLosesPublicAccess_DetectsChange()
    {
        // Arrange
        const string Original = "public class Host { public sealed class Item { } }";
        const string Restricted = "public class Host { protected internal sealed class Item { } }";

        // Act
        var original = ReadSource(Original);

        // Assert
        original.Should().NotEqual(ReadSource(Restricted));
    }

    [Fact]
    public void Signatures_EnumStorageOrValueChanges_AreVisible()
    {
        // Arrange
        const string Original = "public enum Choice : byte { Primary = 1 }";

        // Act
        var original = ReadSource(Original);

        // Assert
        original.Should().NotEqual(ReadSource("public enum Choice : int { Primary = 1 }"));
        original.Should().NotEqual(ReadSource("public enum Choice : byte { Primary = 2 }"));
    }

    [Fact]
    public void Signatures_DetectDefaultsNullabilityAndConstraints_IgnoreImplementationDetails()
    {
        // Arrange
        const string Original =
            "public class Host { public string Open<T>(int mode = 1) where T : class => string.Empty; }";
        const string Changed = "public class Host { public string? Open<T>(int mode = 2) where T : struct => null; }";
        const string Internal =
            "public class Host { private int field; public string Open<T>(int mode = 1) where T : class => field.ToString(); }";

        // Act
        var original = ReadSource(Original);

        // Assert
        original.Should().Equal(ReadSource(Internal));
        original.Should().NotEqual(ReadSource(Changed));
        original.Should().Contain(line => line.Contains("mode = 1") && line.Contains("where T : class"));
    }

    private static string[] ReadSource(string source)
    {
        var compilation = CSharpCompilation.Create("Contract", [CSharpSyntaxTree.ParseText(source)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
        return PublicApi.Read(compilation.Assembly);
    }
}
