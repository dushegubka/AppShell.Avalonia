namespace AppShell.Avalonia.Themes;

using System.Globalization;
using global::Avalonia;
using global::Avalonia.Data.Converters;
using global::Avalonia.Media;

/// <summary>Keeps the requested toast coordinates intact while the input pane is visible.</summary>
internal sealed class ToastViewportConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values is not [var position, Rect bounds, Rect viewport, double inset] || inset <= 0)
        {
            return values[0] as ITransform;
        }

        // A stack starts at the origin. A positioned toast already has its Canvas coordinates.
        var right = Math.Max(0, viewport.Width - bounds.Width);
        var bottom = Math.Max(0, viewport.Height - inset - bounds.Height);
        return position switch
        {
            TranslateTransform stack when stack.X > right || stack.Y > bottom =>
                new TranslateTransform(Math.Min(stack.X, right), Math.Min(stack.Y, bottom)),
            Point item when item.X > right || item.Y > bottom =>
                new TranslateTransform(Math.Min(0, right - item.X), Math.Min(0, bottom - item.Y)),
            _ => position as ITransform
        };
    }
}
