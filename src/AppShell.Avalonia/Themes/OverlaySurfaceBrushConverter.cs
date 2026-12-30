namespace AppShell.Avalonia.Themes;

using System.Globalization;
using global::Avalonia.Data.Converters;
using global::Avalonia.Media;
using global::Avalonia.Media.Immutable;

internal sealed class OverlaySurfaceBrushConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
        ToBrush(values[0]) ?? ToBrush(values[1]) ?? ToBrush(values[2]);

    private static IBrush? ToBrush(object? value) => value switch
    {
        IBrush brush => brush,
        Color color => new ImmutableSolidColorBrush(color),
        _ => null
    };
}
