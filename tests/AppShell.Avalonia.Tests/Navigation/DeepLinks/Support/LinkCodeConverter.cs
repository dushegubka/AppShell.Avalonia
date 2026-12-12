namespace AppShell.Avalonia.Tests.Navigation.DeepLinks.Support;

using System.Globalization;
using global::AppShell.Avalonia.Navigation.DeepLinks;

internal sealed class LinkCodeConverter : IDeepLinkConverter<LinkCode>
{
    public static bool TryParse(string text, out LinkCode value)
    {
        value = default;
        if (!text.StartsWith('P') || !int.TryParse(text.AsSpan(1), CultureInfo.InvariantCulture, out var number))
        {
            return false;
        }

        value = new LinkCode(number);
        return true;
    }

    public static string Format(LinkCode value) => "P" + value.Value.ToString(CultureInfo.InvariantCulture);
}
