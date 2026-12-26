namespace AppShell.Avalonia.SampleApp.Examples.PanelLabs;

using static Localization.Strings;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Layout;
using global::Avalonia.Media;

internal static class SheetHeight
{
    internal static Slider Create()
    {
        var slider = new Slider
        {
            Minimum = 30,
            Maximum = 90,
            Value = 55,
            TickFrequency = 5,
            IsSnapToTickEnabled = true,
            Height = 38,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Template = new FuncControlTemplate<Slider>(BuildTrack)
        };
        AutomationProperties.SetName(slider, Pick("Высота панели в процентах", "Sheet height, percent"));
        return slider;
    }

    private static Panel BuildTrack(Slider slider, INameScope scope)
    {
        var accent = Brush.Parse("#4A30E5");
        var thumb = new Thumb
        {
            Name = "PART_Thumb",
            Width = 20,
            Height = 20,
            Template = new FuncControlTemplate<Thumb>((_, _) => new Border
            {
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(3),
                BorderBrush = accent,
                Background = Brushes.White
            })
        };
        scope.Register("PART_Thumb", thumb);
        var track = new Track
        {
            Orientation = Orientation.Horizontal,
            Name = "PART_Track",
            Thumb = thumb,
            Minimum = slider.Minimum,
            Maximum = slider.Maximum,
            [!Track.ValueProperty] = slider[!!RangeBase.ValueProperty]
        };
        scope.Register("PART_Track", track);
        var background = new Border
        {
            Height = 5,
            CornerRadius = new CornerRadius(3),
            Background = Brush.Parse("#D9DEEF"),
            Margin = new Thickness(8, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        var fill = new Border
        {
            Height = 5,
            HorizontalAlignment = HorizontalAlignment.Left,
            CornerRadius = new CornerRadius(3),
            Background = accent,
            Margin = new Thickness(8, 0),
            VerticalAlignment = VerticalAlignment.Center
        };

        void UpdateFill() => fill.Width = (slider.Value - slider.Minimum) / (slider.Maximum - slider.Minimum)
                                          * Math.Max(0, track.Bounds.Width - thumb.Width);

        track.SizeChanged += (_, _) => UpdateFill();
        track.PropertyChanged += (_, args) =>
        {
            if (args.Property == Track.ValueProperty)
            {
                UpdateFill();
            }
        };
        return new Panel { Background = Brushes.Transparent, Children = { background, fill, track } };
    }
}
