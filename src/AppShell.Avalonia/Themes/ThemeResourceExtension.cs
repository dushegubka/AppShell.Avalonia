namespace AppShell.Avalonia.Themes;

using System.Globalization;
using global::Avalonia;
using global::Avalonia.Data;
using global::Avalonia.Data.Converters;
using global::Avalonia.Markup.Xaml.MarkupExtensions;

// Resolve both keys on the target so nested overrides work even when the template
// lives in Application.Styles. A dictionary alias would resolve on its owner instead.
internal sealed class ThemeResourceExtension(string key, string fallback)
{
    private static readonly FirstDefined Converter = new();

    public MultiBinding ProvideValue() => new()
    {
        Bindings = { new DynamicResourceExtension(key), new DynamicResourceExtension(fallback) },
        Converter = Converter
    };

    private sealed class FirstDefined : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
            values[0] is { } value && value != AvaloniaProperty.UnsetValue ? value : values[1];
    }
}
