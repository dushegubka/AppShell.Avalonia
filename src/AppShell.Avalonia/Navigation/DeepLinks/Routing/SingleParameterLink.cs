namespace AppShell.Avalonia.Navigation.DeepLinks.Routing;

using System.Globalization;
using global::AppShell.Avalonia.Navigation.Contracts;

// Existing Map overloads accept only absolute patterns with one final parameter.
internal static class SingleParameterLink
{
    private const string InvalidPattern = "Use an absolute URI ending in a single /{parameter} segment.";
    private const string InvalidSegment = "The input must round-trip as a single non-empty path segment.";

    internal static LinkRoute Create<TInput>(string pattern, object target,
        Func<TInput, CancellationToken, Task<NavigationResult>> open, Delegate? result = null)
        where TInput : IParsable<TInput>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);
        ArgumentNullException.ThrowIfNull(open);
        var start = pattern.LastIndexOf('/') + 1;
        if (start == 0 || pattern.Length - start < 3 || pattern[start] != '{' || pattern[^1] != '}' ||
            pattern.IndexOf('{') != start || pattern.IndexOf('}') != pattern.Length - 1 ||
            pattern.LastIndexOf('{') != start ||
            !Uri.TryCreate(pattern[..start], UriKind.Absolute, out var prefix) || !IsSupported(prefix))
        {
            throw new ArgumentException(InvalidPattern, nameof(pattern));
        }

        var key = pattern[(start + 1)..^1];
        var segments = prefix.AbsolutePath.Split('/').Skip(1).SkipLast(1)
            .Select(static part => new LinkSegment(Uri.UnescapeDataString(part)))
            .Append(new LinkSegment(key, true)).ToArray();
        var parsed = new LinkPattern(pattern, prefix.GetLeftPart(UriPartial.Authority), segments, null);
        return new LinkRoute(parsed, null, target, values => values.Get<TInput>(key),
            (values, input) => values.Set(key, (TInput)input),
            (match, token) => open((TInput)match.Input!, token), result, prefix,
            (segment, token) => TInput.TryParse(segment, CultureInfo.InvariantCulture, out var value)
                ? open(value, token)
                : Task.FromResult(NavigationResult.UnknownPage));
    }

    internal static Uri CreateUri(Uri prefix, string segment)
    {
        if (segment is "." or "..")
        {
            throw new ArgumentException(InvalidSegment, nameof(segment));
        }

        var uri = new Uri(prefix, Uri.EscapeDataString(segment));
        if (!string.Equals(ReadSegment(uri), segment, StringComparison.Ordinal))
        {
            throw new ArgumentException(InvalidSegment, nameof(segment));
        }

        return uri;
    }

    internal static string? ReadSegment(Uri link)
    {
        var path = link.AbsolutePath;
        var segment = Uri.UnescapeDataString(path[(path.LastIndexOf('/') + 1)..]);
        return IsValidSegment(segment) ? segment : null;
    }

    internal static bool IsValidSegment(string segment) =>
        !string.IsNullOrWhiteSpace(segment) && segment is not "." and not ".." &&
        !segment.Contains('/') && !segment.Contains('\\') && !segment.Any(char.IsControl);

    internal static bool IsSupported(Uri uri) =>
        uri.IsAbsoluteUri && uri.IsWellFormedOriginalString() && !uri.IsFile &&
        uri.Host.Length > 0 && uri.UserInfo.Length == 0 &&
        uri.Fragment.Length == 0 && uri.Query.Length == 0;
}
