namespace AppShell.Avalonia.Atlas.Controls;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::Avalonia.Styling;

public sealed partial class ProfileBar : UserControl
{
    public ProfileBar()
    {
        InitializeComponent();
    }

    private void ToggleTheme(object? sender, RoutedEventArgs args)
    {
        if (TopLevel.GetTopLevel(this) is Window window)
        {
            window.RequestedThemeVariant =
                ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
        }
    }
}
