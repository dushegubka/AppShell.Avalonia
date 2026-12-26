namespace AppShell.Avalonia.Navigation.DeepLinks.Routing;

using System.Globalization;

internal sealed record LinkAddress(
    string Origin,
    string[] Path,
    List<KeyValuePair<string, string?>> Query,
    string? Fragment)
{
    internal static LinkAddress? Parse(Uri uri, DeepLinkOptions options, bool legacyScalar = false)
    {
        var raw = uri.OriginalString;
        if (raw.Length == 0 || raw.Length > options.MaxUriLength || raw.Contains('\\') ||
            raw.Any(static c => char.IsControl(c) || char.IsWhiteSpace(c)) ||
            raw.StartsWith("//", StringComparison.Ordinal))
        {
            return null;
        }

        var origin = string.Empty;
        if (uri.IsAbsoluteUri)
        {
            if (uri.IsFile || uri.Host.Length == 0 || uri.UserInfo.Length != 0 || !uri.IsWellFormedOriginalString())
            {
                return null;
            }

            var scheme = raw.IndexOf("://", StringComparison.Ordinal);
            if (scheme < 1)
            {
                return null;
            }

            var end = raw.IndexOfAny(['/', '?', '#'], scheme + 3);
            var authority = end < 0 ? raw : raw[..end];
            if (authority.Contains('@') || authority.Contains('%'))
            {
                return null;
            }

            origin = uri.GetLeftPart(UriPartial.Authority);
            raw = end < 0 ? "/" : raw[end..];
        }
        else if (!raw.StartsWith('/'))
        {
            return null;
        }

        string? fragment = null;
        var hash = raw.IndexOf('#');
        if (hash >= 0)
        {
            if (!Decode(raw[(hash + 1)..], out fragment))
            {
                return null;
            }

            raw = raw[..hash];
        }

        var query = new List<KeyValuePair<string, string?>>();
        var question = raw.IndexOf('?');
        if (question >= 0)
        {
            foreach (var pair in raw[(question + 1)..].Split('&'))
            {
                var equals = pair.IndexOf('=');
                string? value = null;
                if (query.Count >= options.MaxParameters ||
                    !Decode(equals < 0 ? pair : pair[..equals], out var key) || key.Length == 0 || key == "#" ||
                    equals >= 0 && !Decode(pair[(equals + 1)..], out value, allowNestedUri: true))
                {
                    return null;
                }

                query.Add(new(key, value));
            }

            raw = raw[..question];
        }

        if (options.IgnoreTrailingSlash && raw.Length > 1 && raw.EndsWith('/'))
        {
            raw = raw[..^1];
        }

        var path = raw.Length <= 1 ? [] : raw[1..].Split('/');
        for (var i = 0; i < path.Length; i++)
        {
            // Legacy scalar routes allow empty literals and once-decoded values such as "%20".
            if (legacyScalar)
            {
                if (path[i].Length == 0)
                {
                    continue;
                }

                var decoded = Uri.UnescapeDataString(path[i]);
                if (!SingleParameterLink.IsValidSegment(decoded))
                {
                    return null;
                }

                path[i] = decoded;
                continue;
            }

            if (!Decode(path[i], out var part) || !SafeSegment(part) && !(part.Length == 0 && i == path.Length - 1))
            {
                return null;
            }

            path[i] = part;
        }

        return new LinkAddress(origin, path, query, fragment);
    }

    private static bool Decode(string text, out string value, bool allowNestedUri = false)
    {
        value = string.Empty;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] != '%')
            {
                continue;
            }

            if (i + 2 >= text.Length || !Uri.IsHexDigit(text[i + 1]) || !Uri.IsHexDigit(text[i + 2]))
            {
                return false;
            }

            i += 2;
        }

        value = Uri.UnescapeDataString(text);
        // UnescapeDataString leaves invalid UTF-8 byte sequences escaped.
        // An encoded absolute URI in a query may itself contain escaped delimiters.
        return !value.Any(char.IsControl) && (!HasEscape(value) ||
                                              allowNestedUri && text.Contains("%25", StringComparison.Ordinal) &&
                                              Uri.TryCreate(value, UriKind.Absolute, out var nested) &&
                                              nested.IsWellFormedOriginalString());
    }

    private static bool HasEscape(string value)
    {
        for (var i = 0; i + 2 < value.Length; i++)
        {
            if (value[i] == '%' && Uri.IsHexDigit(value[i + 1]) && Uri.IsHexDigit(value[i + 2]))
            {
                return true;
            }
        }

        return false;
    }

    internal static bool SafeSegment(string value) =>
        !string.IsNullOrWhiteSpace(value) && value is not "." and not ".." &&
        !value.Contains('/') && !value.Contains('\\') && !value.Any(char.IsControl) && !HasEscape(value);

    internal bool Matches(LinkPattern pattern, DeepLinkOptions options)
    {
        if (!string.Equals(Origin, pattern.Origin, StringComparison.OrdinalIgnoreCase) ||
            Path.Length < pattern.Required || !pattern.HasTail && Path.Length > pattern.Segments.Length ||
            pattern.Fragment is not null && Fragment != pattern.Fragment)
        {
            return false;
        }

        for (var i = 0; i < Math.Min(Path.Length, pattern.Segments.Length); i++)
        {
            var segment = pattern.Segments[i];
            if (!segment.Parameter && !string.Equals(Path[i], segment.Value,
                    options.IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    internal DeepLinkValues? Bind(LinkPattern pattern, DeepLinkOptions options)
    {
        var values = new DeepLinkValues(options);
        var count = Query.Count;
        if (Fragment is not null && pattern.Fragment is null)
        {
            values.Add("#", Fragment);
            count++;
        }

        for (var i = 0; i < pattern.Segments.Length; i++)
        {
            var segment = pattern.Segments[i];
            if (!segment.Parameter)
            {
                continue;
            }

            if (Query.Any(pair => StringComparer.OrdinalIgnoreCase.Equals(pair.Key, segment.Value)))
            {
                return null;
            }

            if (i >= Path.Length)
            {
                // Later optional path keys are still reserved, even when a segment is omitted.
                continue;
            }

            var value = segment.Tail ? string.Join("/", Path, i, Path.Length - i) : Path[i];
            if (Path[i].Length == 0 || segment.Tail && Path[^1].Length == 0 || !Accepts(segment.Constraint, value))
            {
                return null;
            }

            values.Add(segment.Value, value);
            count++;
        }

        if (count > options.MaxParameters)
        {
            return null;
        }

        foreach (var (key, value) in Query)
        {
            if (value is null)
            {
                values.SetEmptyList(key);
            }
            else
            {
                values.Add(key, value);
            }
        }

        return values;
    }

    internal static bool Accepts(LinkConstraint constraint, string value) => constraint switch
    {
        LinkConstraint.None => true,
        LinkConstraint.Guid => Guid.TryParseExact(value, "D", out _),
        LinkConstraint.Int => int.TryParse(value, CultureInfo.InvariantCulture, out _),
        LinkConstraint.Long => long.TryParse(value, CultureInfo.InvariantCulture, out _),
        LinkConstraint.Decimal => decimal.TryParse(value, CultureInfo.InvariantCulture, out _),
        LinkConstraint.Date => DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out _),
        LinkConstraint.Bool => bool.TryParse(value, out _),
        _ => false
    };
}
