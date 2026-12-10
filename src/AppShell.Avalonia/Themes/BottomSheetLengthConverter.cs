namespace AppShell.Avalonia.Themes;

using System.Globalization;
using global::Avalonia;
using global::Avalonia.Data.Converters;

internal sealed class BottomSheetLengthConverter : IMultiValueConverter
{
    public object Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
        values is [double requestedLength, double viewportHeight]
            ? Math.Min(requestedLength, viewportHeight)
            : AvaloniaProperty.UnsetValue;
}
