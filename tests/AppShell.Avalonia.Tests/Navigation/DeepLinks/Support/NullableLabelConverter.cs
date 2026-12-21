namespace AppShell.Avalonia.Tests.Navigation.DeepLinks.Support;

using global::AppShell.Avalonia.Navigation.DeepLinks;

internal sealed class NullableLabelConverter : IDeepLinkConverter<string?>
{
    public static bool TryParse(string text, out string? value)
    {
        value = text.Length == 0 ? null : text[1..];
        return text.Length == 0 || text[0] == '+';
    }

    public static string Format(string? value) => value is null ? string.Empty : "+" + value;
}
