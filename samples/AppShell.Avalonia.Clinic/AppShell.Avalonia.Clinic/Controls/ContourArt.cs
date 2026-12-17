namespace AppShell.Avalonia.Clinic.Controls;

using global::Avalonia;
using global::Avalonia.Media;

/// <summary>One scalable illustration shared by the patient header and the lock screen.</summary>
public static class ContourArt
{
    public static DrawingImage Image { get; } = Draw();

    private static DrawingImage Draw()
    {
        var group = new DrawingGroup();
        using (var context = group.Open())
        {
            context.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 340, 170));
            for (var wave = 0; wave < 2; wave++)
            {
                var brush = Brush.Parse(wave == 0 ? "#664C64DB" : "#6F139D98");
                var pen = new Pen(brush, 0.9);
                for (var index = 0; index < 23; index++)
                {
                    var offset = index * 3;
                    var curve = new StreamGeometry();
                    using (var path = curve.Open())
                    {
                        path.BeginFigure(new Point(0, 143 + offset * 0.4), false);
                        if (wave == 0)
                        {
                            path.CubicBezierTo(new Point(128, 180 - offset), new Point(152, 18 - offset),
                                new Point(224, 52 + offset * 0.85));
                            path.CubicBezierTo(new Point(264, 74 + offset), new Point(291, 66 - offset),
                                new Point(340, 6 + offset * 0.6));
                        }
                        else
                        {
                            path.CubicBezierTo(new Point(152, 177 - offset), new Point(165, 128 - offset * 2),
                                new Point(247, 126 - offset * 0.5));
                            path.CubicBezierTo(new Point(292, 125 - offset), new Point(315, 69 + offset),
                                new Point(340, 42 + offset));
                        }

                        path.EndFigure(false);
                    }

                    context.DrawGeometry(null, pen, curve);
                }
            }
        }

        return new DrawingImage { Drawing = group };
    }
}
