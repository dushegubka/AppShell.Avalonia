namespace AppShell.Avalonia.Patchbay.Controls.Artwork;

using global::Avalonia.Media;

public static class Chassis
{
    public static DrawingImage Front { get; } = Draw(false);
    public static DrawingImage Rear { get; } = Draw(true);

    private static DrawingImage Draw(bool rear)
    {
        var group = new DrawingGroup();
        using (var context = group.Open())
        {
            var art = new Metalwork(context);
            Frame(art);
            for (var slot = 0; slot < 4; slot++)
            {
                var y = 16 + slot * 96 + (slot >= 2 ? 48 : 0);
                Bank(art, y, slot % 2 == 0, rear);
            }

            Guide(art);
            if (rear)
            {
                Cooling(art);
            }
            else
            {
                Storage(art);
            }
        }

        return new DrawingImage { Drawing = group };
    }

    private static void Frame(Metalwork art)
    {
        art.Box(0, 0, 420, 608, "#07090D", 7);
        var rail = Metalwork.Satin("#53606C", "#343E4A", "#171D25", false);
        var edge = Metalwork.Satin("#63707B", "#343B44", "#11161D");
        art.Box(2, 1, 416, 13, edge, 3);
        art.Box(2, 594, 416, 13, edge, 3);
        foreach (var x in new[] { 2, 394 })
        {
            art.Box(x, 12, 24, 584, rail, 2);
            art.Box(x + 2, 13, 1, 582, "#59636D");
            for (var u = 0; u < 12; u++)
            {
                var y = 16 + u * 48;
                art.Box(x + 6, y + 4, 13, 8, "#10151C", 1);
                art.Box(x + 6, y + 36, 13, 8, "#10151C", 1);
                art.Text(x + 5, y + 17, (12 - u).ToString("00"), 11, "#C6D0D9");
                art.Line(x + 4, y, x + 21, y, "#10151C");
            }
        }

        for (var i = 0; i < 13; i++)
        {
            art.Box(64 + i * 23, 5, 15, 4, "#080D13", 2);
            art.Box(64 + i * 23, 599, 15, 4, "#080D13", 2);
        }
    }

    private static void Bank(Metalwork art, int y, bool active, bool rear)
    {
        var metal = active
            ? Metalwork.Satin("#535F6C", "#35404C", "#1D252F")
            : Metalwork.Satin("#35414F", "#242E38", "#161E27");
        art.Box(28, y + 1, 364, 93, metal, 3);
        art.Box(29, y + 1, 362, 1, "#667581");
        art.Box(29, y + 92, 362, 2, "#10161D");
        art.Box(60, y + 31, 304, 43, "#070B10", 2);
        art.Box(60, y + 74, 304, 1, "#485564");
        art.Vent(277, y + 10, 17, 3);
        art.Box(44, y + 10, 3, 12, active ? "#50E4BB" : "#62AFFF", 1);
        for (var i = 0; i < 3; i++)
        {
            art.Dot(48, y + 39 + i * 10, 2.4, "#0E1318");
            art.Dot(48, y + 39 + i * 10, 1.6, i == 2 ? "#52606A" : "#56DD9C");
        }

        foreach (var x in new[] { 35, 384 })
        {
            art.Screw(x, y + 12);
            art.Screw(x, y + 81);
        }

        art.Box(373, y + 27, 8, 41, "#10171F", 3);
        art.Box(375, y + 29, 4, 37, "#5A6877", 2);
        for (var i = 0; i < 8; i++)
        {
            var x = 62 + i * 37.5;
            art.Text(x + 9, y + 76, (i + 1).ToString("00"), 11, "#BCC8D4");
            if (rear)
            {
                art.Box(x, y + 30, 34, 2, "#E4AB53");
            }
        }
    }

    private static void Guide(Metalwork art)
    {
        art.Box(28, 209, 364, 46, Metalwork.Satin("#3A444D", "#131920", "#303A45"), 2);
        art.Box(44, 217, 330, 29, "#0A0F14", 4);
        for (var i = 0; i < 9; i++)
        {
            art.Box(53 + i * 35, 213, 30, 37, Metalwork.Satin("#5B6570", "#2B333C", "#161B22"), 4);
            art.Box(56 + i * 35, 218, 24, 26, "#141B22", 2);
        }

        art.Screw(35, 231);
        art.Screw(384, 231);
    }

    private static void Storage(Metalwork art)
    {
        art.Box(28, 449, 364, 142, Metalwork.Satin("#596570", "#2E3844", "#1D242B"), 3);
        art.Box(40, 464, 336, 85, "#060B10", 3);
        var tray = Metalwork.Satin("#66737E", "#303B47", "#171E24");
        for (var i = 0; i < 10; i++)
        {
            var x = 43 + i * 33;
            art.Box(x, 467, 30, 79, tray, 2);
            art.Vent(x + 3, 471, 5, 8);
            art.Box(x + 4, 507, 22, 32, "#101820", 2);
            art.Box(x + 7, 510, 16, 14, "#3D4853", 1);
            art.Box(x + 7, 532, 11, 3, i == 8 ? "#FFB745" : "#4DDFAD", 1);
        }

        art.Text(45, 561, "NVMe   /   ARRAY   01", 11, "#B3BFCA");
        art.Vent(209, 557, 32, 6);
        art.Screw(35, 461);
        art.Screw(384, 577);
    }

    private static void Cooling(Metalwork art)
    {
        art.Box(28, 449, 364, 142, "#303944", 3);
        for (var i = 0; i < 3; i++)
        {
            var x = 90 + 116 * i;
            art.Box(x - 53, 459, 106, 115, "#171F28", 4);
            art.Dot(x, 515, 47, "#090D10");
            for (var j = 0; j < 17; j++)
            {
                var angle = j * Math.Tau / 17;
                art.Line(x, 515, x + 45 * Math.Cos(angle), 515 + 45 * Math.Sin(angle), "#3C4652", 4);
            }

            art.Dot(x, 515, 15, "#161E25");
            art.Dot(x, 515, 8, "#5D6A74");
            art.Screw(x - 45, 468);
            art.Screw(x + 45, 566);
        }
    }
}
