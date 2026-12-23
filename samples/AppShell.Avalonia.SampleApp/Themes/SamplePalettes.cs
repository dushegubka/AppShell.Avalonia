namespace AppShell.Avalonia.SampleApp.Themes;

using global::Avalonia.Styling;

internal static class SamplePalettes
{
    public static ThemeVariant Dune { get; } = new(nameof(Dune), ThemeVariant.Light);
    public static ThemeVariant Forest { get; } = new(nameof(Forest), ThemeVariant.Dark);
}
