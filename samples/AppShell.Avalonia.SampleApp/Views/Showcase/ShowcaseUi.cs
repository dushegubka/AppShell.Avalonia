using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace AppShell.Avalonia.SampleApp.Views.Showcase;

internal static class ShowcaseUi
{
    internal static readonly IBrush Ink = Brush.Parse("#101322");
    internal static readonly IBrush Secondary = Brush.Parse("#505568");
    internal static readonly IBrush Line = Brush.Parse("#DFE1EB");
    internal static readonly IBrush Accent = Brush.Parse("#5037EB");
    internal static readonly IBrush Night = Brush.Parse("#191E30");
    internal const string Back = "M21,12 H3 M11,4 L3,12 11,20";
    internal const string Close = "M5,5 L19,19 M19,5 L5,19";
    internal const string Terminal = "M3,5 L10,12 3,19 M12,19 H21";
    internal const string Envelope = "M2,4 H22 V20 H2 Z M2,5 L12,13 22,5";
    internal const string Down = "M6,9 L12,15 18,9";

    internal static TextBlock Label(string value, double size = 14, bool bold = false, IBrush? color = null) =>
        new()
        {
            Text = value,
            Foreground = color ?? Ink,
            FontSize = size,
            FontWeight = bold ? FontWeight.Bold : FontWeight.Normal,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };

    internal static Grid Icon(string path, IBrush? brush = null)
    {
        return new Grid
        {
            Width = 24, Height = 24,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new global::Avalonia.Controls.Shapes.Path
                {
                    Data = StreamGeometry.Parse(path),
                    Stroke = brush ?? Ink,
                    StrokeThickness = 1.65,
                    StrokeJoin = PenLineJoin.Round,
                    StrokeLineCap = PenLineCap.Round
                }
            }
        };
    }

    internal static StackPanel Row(params Control[] items)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9 };
        foreach (var item in items)
            row.Children.Add(item);
        return row;
    }

    internal static Button ActionButton(Control content, Action click, bool primary = false)
    {
        var button = new Button
        {
            Content = content,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = primary ? new Thickness(15, 8) : new Thickness(7),
            CornerRadius = new CornerRadius(8)
        };
        if (primary)
            button.Classes.Add("primary");
        else
        {
            button.Background = Brushes.Transparent;
            button.BorderThickness = new Thickness(0);
        }

        button.Click += (_, _) => click();
        return button;
    }

    internal static Button IconButton(string path, string hint, Action click, IBrush? color = null)
    {
        var button = ActionButton(Icon(path, color), click);
        ToolTip.SetTip(button, hint);
        global::Avalonia.Automation.AutomationProperties.SetName(button, hint);
        return button;
    }

    internal static T Place<T>(this T control, int column = 0, int row = 0) where T : Control
    {
        Grid.SetColumn(control, column);
        Grid.SetRow(control, row);
        return control;
    }
}
