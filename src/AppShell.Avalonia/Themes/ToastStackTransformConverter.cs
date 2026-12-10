namespace AppShell.Avalonia.Themes;

using System.Globalization;
using global::Avalonia;
using global::Avalonia.Data.Converters;
using global::Avalonia.Media;

internal sealed class ToastStackTransformConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Point position ? new TranslateTransform(position.X, position.Y) : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        AvaloniaProperty.UnsetValue;
}
