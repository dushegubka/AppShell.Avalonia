namespace AppShell.Avalonia.Navigation.DeepLinks.Routing;

using System.Text;

internal static class LinkWriter
{
    private const string InvalidInput = "The input cannot be represented by this deep link.";

    internal static Uri Create(LinkPattern pattern, DeepLinkValues values, DeepLinkOptions options)
    {
        var items = values.Items.ToDictionary(static pair => pair.Key, static pair => pair.Value,
            StringComparer.OrdinalIgnoreCase);
        var uri = new StringBuilder(pattern.Origin);
        var skipped = false;
        foreach (var segment in pattern.Segments)
        {
            if (!segment.Parameter)
            {
                uri.Append('/').Append(Uri.EscapeDataString(segment.Value));
                continue;
            }

            if (!items.Remove(segment.Value, out var parts) && segment.Optional)
            {
                skipped = true;
                continue;
            }

            if (skipped || parts is not { Count: 1 } || !LinkAddress.Accepts(segment.Constraint, parts[0]))
            {
                throw new ArgumentException(InvalidInput);
            }

            foreach (var part in segment.Tail ? parts[0].Split('/') : [parts[0]])
            {
                if (!LinkAddress.SafeSegment(part))
                {
                    throw new ArgumentException(InvalidInput);
                }

                uri.Append('/').Append(Uri.EscapeDataString(part));
            }
        }

        if (uri.Length == pattern.Origin.Length)
        {
            uri.Append('/');
        }

        var fragment = pattern.Fragment;
        if (items.Remove("#", out var fragments))
        {
            if (fragments.Count != 1 || fragment is not null)
            {
                throw new ArgumentException(InvalidInput);
            }

            fragment = fragments[0];
        }

        var separator = '?';
        foreach (var (key, list) in items)
        {
            if (list.Count == 0)
            {
                uri.Append(separator).Append(Uri.EscapeDataString(key));
                separator = '&';
            }

            foreach (var value in list)
            {
                uri.Append(separator).Append(Uri.EscapeDataString(key)).Append('=').Append(Uri.EscapeDataString(value));
                separator = '&';
            }
        }

        if (fragment is not null)
        {
            uri.Append('#').Append(Uri.EscapeDataString(fragment));
        }

        var result = new Uri(uri.ToString(), pattern.Origin.Length == 0 ? UriKind.Relative : UriKind.Absolute);
        if (LinkAddress.Parse(result, options)?.Bind(pattern, options) is null)
        {
            throw new ArgumentException(InvalidInput);
        }

        return result;
    }
}
