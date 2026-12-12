namespace AppShell.Avalonia.Navigation.DeepLinks.Routing;

// Compiled into the runtime and the analyzer so both accept the same route grammar.
internal sealed class LinkPattern
{
    internal LinkPattern(string text, string origin, LinkSegment[] segments, string? fragment)
    {
        Text = text;
        Origin = origin;
        Segments = segments;
        Fragment = fragment;
    }

    internal string Text { get; }
    internal string Origin { get; }
    internal LinkSegment[] Segments { get; }
    internal string? Fragment { get; }
    internal int Required => Segments.Count(static segment => !segment.Optional);
    internal bool HasTail => Segments.Length > 0 && Segments[Segments.Length - 1].Tail;

    internal static LinkPattern? Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Any(static c => char.IsControl(c) || c == '\\'))
        {
            return null;
        }

        var hash = text.IndexOf('#');
        var fragment = hash < 0 ? null : text.Substring(hash + 1);
        if (fragment != null && (fragment.Length == 0 || fragment.IndexOf('#') >= 0))
        {
            return null;
        }

        var path = hash < 0 ? text : text.Substring(0, hash);
        var origin = string.Empty;
        var scheme = path.IndexOf("://", StringComparison.Ordinal);
        if (scheme >= 0)
        {
            var slash = path.IndexOf('/', scheme + 3);
            var authority = slash < 0 ? path : path.Substring(0, slash);
            if (!Uri.TryCreate(authority, UriKind.Absolute, out var uri) || uri.IsFile ||
                !uri.IsWellFormedOriginalString() || uri.Host.Length == 0 || authority.IndexOf('@') >= 0 ||
                uri.Query.Length != 0 || uri.AbsolutePath.Length > 1)
            {
                return null;
            }

            origin = uri.GetLeftPart(UriPartial.Authority);
            path = slash < 0 ? "/" : path.Substring(slash);
        }

        if (!path.StartsWith("/", StringComparison.Ordinal))
        {
            return null;
        }

        var parts = path == "/" ? Array.Empty<string>() : path.Substring(1).Split('/');
        var segments = new LinkSegment[parts.Length];
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var optional = false;
        for (var index = 0; index < parts.Length; index++)
        {
            var part = parts[index];
            if (part.Length == 0 && index != parts.Length - 1 || part == "." || part == "..")
            {
                return null;
            }

            if (!part.StartsWith("{", StringComparison.Ordinal))
            {
                if (optional || part.IndexOfAny(new[] { '{', '}', '?', '%' }) >= 0)
                {
                    return null;
                }

                segments[index] = new LinkSegment(part);
                continue;
            }

            if (!part.EndsWith("}", StringComparison.Ordinal))
            {
                return null;
            }

            var token = part.Substring(1, part.Length - 2);
            var tail = token.StartsWith("*", StringComparison.Ordinal);
            var canSkip = token.EndsWith("?", StringComparison.Ordinal);
            if (optional && !canSkip || tail && (canSkip || index != parts.Length - 1))
            {
                return null;
            }

            optional = canSkip;
            var pair = token.Substring(tail ? 1 : 0, token.Length - (tail ? 1 : 0) - (canSkip ? 1 : 0)).Split(':');
            if (pair.Length > 2 || pair[0].Length == 0 || !names.Add(pair[0]) ||
                pair[0].Any(static c => !char.IsLetterOrDigit(c) && c != '_' && c != '-'))
            {
                return null;
            }

            var constraint = LinkConstraint.None;
            if (pair.Length == 2 && (tail || !Enum.TryParse(pair[1], true, out constraint) ||
                                     constraint == LinkConstraint.None || !constraint.ToString()
                                         .Equals(pair[1], StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            segments[index] = new LinkSegment(pair[0], true, constraint, canSkip, tail);
        }

        return new LinkPattern(text, origin, segments, fragment);
    }

    // Zero denotes the same precedence. Exact lengths outrank trailing optional parameters.
    internal int Compare(LinkPattern other)
    {
        for (var i = 0; i < Math.Min(Segments.Length, other.Segments.Length); i++)
        {
            var order = other.Segments[i].Priority.CompareTo(Segments[i].Priority);
            if (order != 0)
            {
                return order;
            }
        }

        var length = Segments.Length.CompareTo(other.Segments.Length);
        return length != 0 ? length : (other.Fragment != null).CompareTo(Fragment != null);
    }

    internal bool Conflicts(LinkPattern other, bool ignoreCase)
    {
        if (!StringComparer.OrdinalIgnoreCase.Equals(Origin, other.Origin) ||
            !StringComparer.Ordinal.Equals(Fragment, other.Fragment) || Compare(other) != 0)
        {
            return false;
        }

        var comparer = ignoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        for (var i = 0; i < Segments.Length; i++)
        {
            var a = Segments[i];
            var b = other.Segments[i];
            if (!a.Parameter && !comparer.Equals(a.Value, b.Value))
            {
                return false;
            }

            if (a.Constraint != b.Constraint && !a.Optional && !b.Optional &&
                !(IsNumber(a.Constraint) && IsNumber(b.Constraint)))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsNumber(LinkConstraint value) =>
        value is LinkConstraint.Int or LinkConstraint.Long or LinkConstraint.Decimal;
}
