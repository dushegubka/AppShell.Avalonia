namespace AppShell.Avalonia.Patchbay.Controls.Artwork;

using global::Avalonia.Media;

public static class Optic
{
    public static DrawingImage Image { get; } = Draw();

    public static DrawingImage Adapter { get; } = DrawAdapter();

    private static DrawingImage DrawAdapter()
    {
        var group = new DrawingGroup();
        using (var context = group.Open())
        {
            var art = new Metalwork(context);
            var casing = Metalwork.Satin("#7BBAF4", "#357BC8", "#153A69");
            art.Box(2, 4, 144, 48, casing, 3);
            art.Box(57, 0, 29, 56, "#235791", 2);
            art.Box(61, 2, 21, 52, casing, 2);
            art.Box(51, 11, 40, 35, "#183767", 3);
            art.Box(54, 14, 34, 29, "#2470B8");
            for (var i = 0; i < 2; i++)
            {
                art.Box(8 + i * 95, 10, 36, 36, "#0E2135", 3);
                art.Dot(26 + i * 95, 28, 12, "#1F5482");
                art.Dot(26 + i * 95, 28, 7, "#D5E1ED");
                art.Dot(26 + i * 95, 28, 4, "#09182A");
            }
        }

        return new DrawingImage { Drawing = group };
    }

    private static DrawingImage Draw()
    {
        var group = new DrawingGroup();
        using (var context = group.Open())
        {
            var art = new Metalwork(context);
            art.Box(0, 0, 218, 68, "Transparent");
            art.Box(22, 45, 181, 18, "#0B1118", 6);
            art.Box(67, 16, 147, 36, "#293C36");
            for (var i = 0; i < 8; i++)
            {
                art.Box(200, 18 + i * 4, 13, 2, "#D2AB4D");
            }

            art.Box(35, 8, 164, 50, Metalwork.Satin("#F1F4F4", "#B5C0C9", "#576674"), 3);
            art.Box(91, 13, 96, 38, "#E8E9E9", 1);
            art.Text(95, 16, "SFP+   10G  LR", 9, "#16212B");
            for (var i = 0; i < 29; i++)
            {
                art.Box(96 + i * 3, 32, i % 3 == 0 ? 2 : 1, 13, "#233340");
            }

            art.Box(21, 6, 51, 54, Metalwork.Satin("#E9EEF0", "#747E8B", "#3B4650"), 3);
            art.Box(8, 10, 44, 46, "#111B23", 2);
            for (var i = 0; i < 2; i++)
            {
                art.Box(10, 12 + i * 22, 39, 20, "#275AA0", 2);
                art.Box(12, 14 + i * 22, 24, 16, "#142933", 2);
                art.Dot(20, 22 + i * 22, 5, "#030A0C");
            }

            art.Box(53, 6, 9, 54, "#3497EB", 1);
        }

        return new DrawingImage { Drawing = group };
    }
}
