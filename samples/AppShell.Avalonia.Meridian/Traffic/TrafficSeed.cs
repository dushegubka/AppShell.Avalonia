namespace AppShell.Avalonia.Meridian.Traffic;

public static class TrafficSeed
{
    public const int FeaturedId = 0;
    public const int OpeningMinute = 14 * 60 + 32;
    public const int Days = 14;
    public const int MinutesPerDay = 24 * 60;
    private const string FlightFormat = "{0} {1:000}";

    public static IReadOnlyList<Gate> Gates { get; } = Array.AsReadOnly(Enum.GetValues<Gate>());

    // A repeatable, fictional traffic sample. Stand B03 has three turns during the featured flight.
    internal static Flight[] Create()
    {
        (string Prefix, string City, string Airport)[] routes =
        [
            ("NV", "Стокгольм", "ARN"), ("AR", "Ереван", "EVN"), ("TL", "Тбилиси", "TBS"),
            ("SK", "Осло", "OSL"), ("KT", "Казань", "KZN"), ("IN", "Стамбул", "IST"),
            ("BX", "Берлин", "BER"), ("KA", "Алматы", "ALA"), ("SV", "Сочи", "AER"),
            ("DU", "Дубай", "DXB"), ("NT", "Новосибирск", "OVB"), ("LV", "Рига", "RIX"),
            ("AM", "Амстердам", "AMS"), ("BK", "Баку", "GYD"), ("VD", "Вена", "VIE"),
            ("HL", "Хельсинки", "HEL"), ("MN", "Минск", "MSQ")
        ];
        string[] aircraft = ["A320neo", "B737-800", "A321", "A220-300"];
        var result = new List<Flight>(2800)
        {
            new(FeaturedId, "MR 402", "Санкт-Петербург", "LED", "A321neo", 186, Gate.A02, 810, 135,
                new Handling(Team.North, 2, 0))
        };
        for (var day = 0; day < Days; day++)
        {
            for (var hour = 0; hour < 24; hour++)
            {
                foreach (var gate in Gates)
                {
                    if (hour is 2 or 3 || day == 0 && gate == Gate.B03 && hour is >= 16 and <= 18 ||
                        gate is Gate.A05 or Gate.B05 && hour is not (6 or 11 or 18 or 22) ||
                        day == 0 && gate == Gate.A02 && hour is >= 13 and <= 15)
                    {
                        continue;
                    }

                    var index = hour * 10 + (int)gate;
                    var route = routes[(index * 7 + day) % routes.Length];
                    var code = string.Format(FlightFormat, route.Prefix, 100 + index * 13 % 891);
                    var start = day * MinutesPerDay + hour * 60 + index * 7 % 11;
                    var team = gate < Gate.B01 ? Team.North : Team.South;
                    result.Add(new Flight(result.Count, code, route.City, route.Airport,
                        aircraft[index % aircraft.Length], 82 + index * 41 % 99, gate, start, 39 + index * 3 % 10,
                        new Handling(team, 1 + index % 3, 0)));
                }
            }
        }

        return result.ToArray();
    }
}
