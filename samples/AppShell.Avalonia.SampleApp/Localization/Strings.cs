using System.Globalization;

namespace AppShell.Avalonia.SampleApp.Localization;

internal static class Strings
{
    internal static bool English { get; set; } =
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en";

    public static string Pick(string russian, string english) => English ? english : russian;
}
