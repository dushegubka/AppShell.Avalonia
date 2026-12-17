namespace AppShell.Avalonia.Tests.Overlays.Popups;

using global::Avalonia.Controls;
using global::Avalonia.Markup.Xaml;

public sealed partial class AnchorView : StackPanel
{
    public AnchorView() => AvaloniaXamlLoader.Load(this);
}
