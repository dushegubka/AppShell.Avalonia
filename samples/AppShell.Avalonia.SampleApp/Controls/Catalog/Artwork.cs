using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AppShell.Avalonia.SampleApp.Controls.Catalog;

public sealed class Artwork : Control
{
    public static readonly StyledProperty<ArtworkKind> KindProperty =
        AvaloniaProperty.Register<Artwork, ArtworkKind>(nameof(Kind));

    private static readonly IBrush Glass = Gradient("#33ADA3FF", "#22715FFF");
    private static readonly IBrush Paper = Gradient("#FAFFFFFF", "#EEFAF9FF");
    private static readonly IBrush Tile = Gradient("#F5F4FF", "#DCD9FA");
    private static readonly IBrush TextLine = Gradient("#D5D3F2", "#A9A7D6");
    private static readonly IBrush Accent = Gradient("#8175FF", "#452AFF");
    private static readonly Pen Outline = new(Brush.Parse("#3D3596"), 1);
    private static readonly Pen GlassEdge = new(Brush.Parse("#BBB4FF"), 0.7);
    private static readonly Pen Divider = new(Brush.Parse("#C7C4EE"), 0.7);
    private static readonly Pen TileEdge = new(Brush.Parse("#A19EDC"), 0.85);
    private static readonly Pen Selection = new(Brush.Parse("#452AFF"), 1.5);

    private static readonly Pen Code = new(Selection.Brush, 2.4, lineCap: PenLineCap.Round,
        lineJoin: PenLineJoin.Round);

    private static readonly Pen GridLine = new(Brush.Parse("#A69FEA"), 0.65, new DashStyle([5, 3], 0));
    private static readonly Pen Guide = new(Selection.Brush, 0.85);

    private static readonly Geometry GridLines = Geometry.Parse(
        "M2 109 L98 64 198 98 102 143 Z M27 117.5 L123 72.5 M52 126 L148 81 M77 134.5 L173 89.5 " +
        "M26 97.75 L126 131.75 M50 86.5 L150 120.5 M74 75.25 L174 109.25");

    private static readonly Geometry Dimensions = Geometry.Parse(
        "M0 56 L-7 81 M58 56 L51 81 M-6 77 H52 M-1 75 L-6 77 -1 79 M47 75 L52 77 47 79 " +
        "M6 74 V77 M16 74 V77 M26 72 V77 M36 74 V77 M46 74 V77");

    private static readonly Geometry Cover = Geometry.Parse(
        "M47 29 L174 57 Q177 57 176 61 L157 132 Q156 136 153 135 L101 125 Q95 131 86 124 " +
        "L29 111 Q26 111 27 107 L44 32 Q45 28 47 29 Z");

    private static readonly Geometry Pages = Geometry.Parse(
        "M33 105 L50 27 Q51 22 58 23 C78 24 103 29 111 39 C121 31 146 41 168 48 " +
        "Q172 49 171 52 L151 127 C132 120 102 109 90 121 C83 110 55 105 33 105 Z");

    private static readonly Geometry Bookmark = Geometry.Parse("M115 114 L111 131 118 128 122 133 126 116 Z");
    private static readonly Geometry Brackets = Geometry.Parse("M68 50 L61 55 66 62 M82 53 L87 60 80 65 M79 47 L69 66");
    private static readonly Geometry Fold = Geometry.Parse("M111 39 L90 121 M85 120 Q91 118 96 124");

    static Artwork()
    {
        AffectsRender<Artwork>(KindProperty);
    }

    public ArtworkKind Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var scale = Math.Min(Bounds.Width / 200, Bounds.Height / 150);
        if (scale <= 0)
            return;

        using var viewport = context.PushTransform(new Matrix(scale, 0, 0, scale,
            Bounds.Width / 2 - 100 * scale, Bounds.Height / 2 - 75 * scale));
        context.DrawGeometry(null, GridLine, GridLines);
        switch (Kind)
        {
            case ArtworkKind.Gallery:
                DrawGallery(context);
                break;
            case ArtworkKind.Playground:
                DrawPlayground(context);
                break;
            case ArtworkKind.Recipes:
                DrawRecipes(context);
                break;
            case ArtworkKind.Showcase:
                DrawShowcase(context);
                break;
        }
    }

    private static LinearGradientBrush Gradient(string start, string end) => new()
    {
        EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        GradientStops = [new GradientStop(Color.Parse(start), 0), new GradientStop(Color.Parse(end), 1)]
    };

    private static void DrawLayer(DrawingContext context, double x, double y, double slope, double width, double height)
    {
        using var plane = context.PushTransform(new Matrix(1, slope, 0, 1, x, y));
        context.DrawRectangle(Glass, GlassEdge, new Rect(0, 0, width, height), 3, 3);
    }

    private static void DrawGallery(DrawingContext context)
    {
        DrawLayer(context, 91, 4, 0.3, 95, 70);
        DrawLayer(context, 72, 21, 0.3, 89, 76);
        using var plane = context.PushTransform(new Matrix(1, 0.3, 0, 1, 48, 20));
        context.DrawRectangle(Paper, Outline, new Rect(0, 0, 98, 87), 7, 7);
        context.DrawRectangle(Tile, TileEdge, new Rect(10, 13, 35, 28), 3, 3);
        context.DrawRectangle(Accent, Selection, new Rect(52, 13, 35, 28), 3, 3);
        context.DrawRectangle(Tile, TileEdge, new Rect(10, 49, 35, 28), 3, 3);
        context.DrawRectangle(Tile, TileEdge, new Rect(52, 49, 35, 28), 3, 3);
    }

    private static void DrawWindow(DrawingContext context, double width, double height)
    {
        context.DrawRectangle(Paper, Outline, new Rect(0, 0, width, height), 7, 7);
        context.DrawLine(Divider, new Point(0, 16), new Point(width, 16));
        context.DrawEllipse(Accent, null, new Point(9, 8), 2.5, 2.5);
        context.DrawEllipse(TextLine, null, new Point(17, 8), 2.5, 2.5);
        context.DrawEllipse(TextLine, null, new Point(25, 8), 2.5, 2.5);
    }

    private static void DrawPlayground(DrawingContext context)
    {
        DrawLayer(context, 113, 4, 0.28, 69, 64);
        DrawLayer(context, 68, 13, 0.28, 95, 80);
        using var plane = context.PushTransform(new Matrix(1, 0.26, 0, 1, 38, 21));
        DrawWindow(context, 113, 89);
        context.DrawLine(Divider, new Point(39, 16), new Point(39, 89));
        for (var y = 28; y <= 60; y += 16)
            context.DrawRectangle(TextLine, null, new Rect(8, y, 23, 5), 2, 2);

        using var panel = context.PushTransform(Matrix.CreateTranslation(48, 30));
        context.DrawRectangle(Glass, Selection, new Rect(0, 0, 58, 45));
        context.DrawGeometry(null, Guide, Dimensions);
        DrawHandle(context, 0, 0);
        DrawHandle(context, 58, 0);
        DrawHandle(context, 0, 45);
        DrawHandle(context, 58, 45);
    }

    private static void DrawHandle(DrawingContext context, double x, double y) =>
        context.DrawRectangle(Brushes.White, Selection, new Rect(x - 2, y - 2, 4, 4), 1, 1);

    private static void DrawRecipes(DrawingContext context)
    {
        DrawLayer(context, 109, 9, 0.28, 83, 68);
        context.DrawGeometry(Tile, Outline, Cover);
        context.DrawGeometry(Accent, Selection, Bookmark);
        context.DrawGeometry(Brushes.White, Outline, Pages);
        context.DrawGeometry(null, TileEdge, Fold);
        context.DrawGeometry(null, Code, Brackets);
        using (context.PushTransform(new Matrix(1, 0.2, -0.25, 1, 54, 72)))
        {
            context.DrawRectangle(TextLine, null, new Rect(0, 0, 39, 3.5), 1, 1);
            context.DrawRectangle(TextLine, null, new Rect(0, 9, 37, 3.5), 1, 1);
            context.DrawRectangle(TextLine, null, new Rect(0, 18, 24, 3.5), 1, 1);
        }

        using (context.PushTransform(new Matrix(1, 0.25, -0.28, 1, 119, 53)))
        {
            context.DrawRectangle(TextLine, null, new Rect(0, 0, 30, 4), 1, 1);
            context.DrawRectangle(TextLine, null, new Rect(0, 11, 40, 4), 1, 1);
            context.DrawRectangle(TextLine, null, new Rect(0, 22, 38, 4), 1, 1);
            context.DrawRectangle(TextLine, null, new Rect(0, 33, 34, 4), 1, 1);
            context.DrawRectangle(TextLine, null, new Rect(0, 44, 24, 4), 1, 1);
        }
    }

    private static void DrawShowcase(DrawingContext context)
    {
        DrawLayer(context, 118, 6, 0.27, 70, 65);
        using (context.PushTransform(new Matrix(1, 0.22, 0, 1, 66, 14)))
        {
            DrawWindow(context, 106, 73);
            context.DrawRectangle(Tile, Divider, new Rect(10, 25, 86, 28), 3, 3);
        }

        using var front = context.PushTransform(new Matrix(1, 0.22, 0, 1, 37, 40));
        DrawWindow(context, 101, 73);
        context.DrawRectangle(Tile, Divider, new Rect(9, 27, 15, 14), 2, 2);
        context.DrawRectangle(Accent, Selection, new Rect(30, 27, 15, 14), 2, 2);
        context.DrawRectangle(Tile, Divider, new Rect(9, 47, 15, 14), 2, 2);
        context.DrawRectangle(Tile, Divider, new Rect(30, 47, 15, 14), 2, 2);
        context.DrawRectangle(TextLine, null, new Rect(55, 28, 35, 3.5), 1, 1);
        context.DrawRectangle(TextLine, null, new Rect(55, 36, 25, 3.5), 1, 1);
        context.DrawRectangle(TextLine, null, new Rect(55, 44, 25, 3.5), 1, 1);
    }
}
