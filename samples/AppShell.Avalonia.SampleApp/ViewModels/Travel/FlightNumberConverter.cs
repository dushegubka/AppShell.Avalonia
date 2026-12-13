namespace AppShell.Avalonia.SampleApp.ViewModels.Travel;

using System.Globalization;
using global::AppShell.Avalonia.Navigation.DeepLinks;

internal sealed class FlightNumberConverter : IDeepLinkConverter<FlightNumber>
{
    private const string Prefix = "TG ";

    public static bool TryParse(string text, out FlightNumber flight)
    {
        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) &&
            number is > 0 and <= 9999)
        {
            flight = new FlightNumber(Prefix + number.ToString(CultureInfo.InvariantCulture));
            return true;
        }

        flight = default;
        return false;
    }

    public static string Format(FlightNumber flight) => flight.Value[Prefix.Length..];
}
