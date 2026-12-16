namespace AppShell.Avalonia.Patchbay.Inventory;

using global::AppShell.Avalonia.Patchbay.Planning;

public static class InventoryMap
{
    public const int Banks = 4;
    public const int Ports = 8;
    public const string Site = "Северный";
    private const int First = 1;
    private const int Second = 2;
    private const string HallOne = "Зал 01";
    private const string HallTwo = "Зал 02";
    private const string HallThree = "Зал 03";

    public static IReadOnlyList<Rack> Racks { get; } =
    [
        new(0, "A-12", HallOne, First, "Агрегация"),
        new(1, "B-07", HallOne, First, "Доступ"),
        new(2, "A-14", HallOne, First, "Резерв"),
        new(3, "C-03", HallTwo, First, "Транспорт"),
        new(4, "D-09", HallTwo, First, "Хранение"),
        new(5, "E-01", HallThree, Second, "Вычисления"),
        new(6, "E-02", HallThree, Second, "Виртуализация"),
        new(7, "F-08", HallThree, Second, "Лаборатория")
    ];

    public static IReadOnlyList<string> Units { get; } = ["U12", "U10", "U07", "U05"];
    public static IReadOnlyList<string> Cards { get; } = ["SW-01", "ODF-01", "SW-02", "ODF-02"];
    public static IReadOnlyList<string> RearCards { get; } = ["UP-01", "TRUNK-01", "UP-02", "TRUNK-02"];

    public static int FindRack(string tag)
    {
        var key = tag.Trim();
        foreach (var rack in Racks)
        {
            if (rack.Name.Equals(key, StringComparison.OrdinalIgnoreCase) ||
                rack.Name.Replace("-", "").Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                return rack.Index;
            }
        }

        return -1;
    }

    public static PatchPlan CreatePlan()
    {
        var lines = new List<Fiber>
        {
            new(1042, new(0, 0, 6), new(1, 1, 3), Jacket.Mint),
            new(1043, new(0, 0, 8), new(1, 0, 1), Jacket.Blue),
            new(1044, new(0, 1, 5), new(1, 2, 2), Jacket.Amber),
            new(1045, new(0, 2, 7), new(1, 0, 3), Jacket.Violet),
            new(1046, new(0, 3, 5), new(1, 2, 4), Jacket.Coral),
            new(1047, new(0, 3, 8), new(1, 3, 1), Jacket.Blue),
            new(1048, new(0, 2, 4), new(1, 3, 3), Jacket.Mint)
        };
        for (var rack = 0; rack < Racks.Count; rack++)
        {
            var next = (rack + 1) % Racks.Count;
            lines.Add(new(1100 + rack, new(rack, 1, 7, true), new(next, 3, 2, true), Jacket.Amber));
            lines.Add(new(1200 + rack, new(rack, 0, 4, true), new(next, 2, 5, true), Jacket.Violet));
            lines.Add(new(1300 + rack, new(rack, 1, 2), new((rack + 2) % Racks.Count, 3, 7), Jacket.Blue));
            if (rack > 1)
            {
                lines.Add(new(1400 + rack, new(rack, 0, 5), new(next, 1, 4), Jacket.Coral));
                lines.Add(new(1500 + rack, new(rack, 2, 6), new(next, 0, 2), Jacket.Mint));
            }
        }

        return new PatchPlan(lines);
    }
}
