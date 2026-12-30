namespace AppShell.Avalonia.Themes;

using System.Globalization;
using global::Avalonia;
using global::Avalonia.Data.Converters;

internal sealed class BottomSheetLengthConverter : IMultiValueConverter
{
    public object Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
        values is [var length, var legacyLength, double viewportHeight] &&
        (length as double? ?? legacyLength as double?) is { } requestedLength
            ? Math.Min(requestedLength, viewportHeight)
            : AvaloniaProperty.UnsetValue;
}
