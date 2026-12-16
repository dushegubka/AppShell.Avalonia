namespace AppShell.Avalonia.Patchbay.Controls.Artwork;

using System.Globalization;
using global::Avalonia.Data.Converters;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Patchbay.Planning;

public sealed class FiberBrush : IValueConverter
{
    private static readonly IReadOnlyDictionary<Jacket, IBrush> _colors = new Dictionary<Jacket, IBrush>
    {
        [Jacket.Mint] = Brush.Parse("#51EDC4"),
        [Jacket.Blue] = Brush.Parse("#56ACFF"),
        [Jacket.Amber] = Brush.Parse("#FFBE59"),
        [Jacket.Violet] = Brush.Parse("#B093FF"),
        [Jacket.Coral] = Brush.Parse("#FF7866")
    };

    public static IBrush For(Jacket color) => _colors[color];

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Jacket color ? For(color) : Brushes.Transparent;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
