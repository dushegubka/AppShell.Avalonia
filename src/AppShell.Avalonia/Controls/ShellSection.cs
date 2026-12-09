namespace AppShell.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Controls;

/// <summary>A top-level destination with its own native navigation stack.</summary>
public sealed class ShellSection : NavigationPage
{
    public static readonly StyledProperty<string?> IdProperty =
        AvaloniaProperty.Register<ShellSection, string?>(nameof(Id));
    public static readonly StyledProperty<object?> BadgeProperty =
        AvaloniaProperty.Register<ShellSection, object?>(nameof(Badge));

    public string? Id
    {
        get => GetValue(IdProperty);
        set => SetValue(IdProperty, value);
    }

    public object? Badge
    {
        get => GetValue(BadgeProperty);
        set => SetValue(BadgeProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(NavigationPage);
}
