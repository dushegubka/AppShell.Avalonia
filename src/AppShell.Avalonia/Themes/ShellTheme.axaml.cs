namespace AppShell.Avalonia.Themes;

using global::Avalonia.Markup.Xaml;
using global::Avalonia.Styling;

/// <summary>Optional standalone control templates for AppShell samples. Add to Application.Styles once.</summary>
public sealed partial class ShellTheme : Styles
{
    public ShellTheme() => AvaloniaXamlLoader.Load(this);
}
