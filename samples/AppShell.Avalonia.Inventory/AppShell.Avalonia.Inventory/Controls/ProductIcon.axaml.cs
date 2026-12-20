namespace AppShell.Avalonia.Inventory.Controls;

using global::Avalonia.Controls;
using global::Avalonia.Media;
using Domain;

public sealed partial class ProductIcon : UserControl
{
    public ProductIcon()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => RenderCategory();
        AttachedToVisualTree += (_, _) => RenderCategory();
    }

    private void RenderCategory()
    {
        if (DataContext is not Product item)
        {
            return;
        }

        var (glyph, ink, tint) = item.Category switch
        {
            Category.Audio => ("Icon.Audio", "Purple", "Lilac"),
            Category.Storage => ("Icon.Drive", "Blue", "Ice"),
            Category.Peripherals => ("Icon.Mouse", "Accent", "Mint"),
            Category.Displays => ("Icon.Screen", "Blue", "Ice"),
            Category.Network => ("Icon.Network", "Purple", "Lilac"),
            Category.Power => ("Icon.Power", "Amber", "Sand"),
            _ => throw new ArgumentOutOfRangeException(nameof(item.Category))
        };
        Icon.Data = this.FindResource(glyph) as Geometry;
        Icon.Stroke = this.FindResource(ink) as IBrush;
        Tile.Background = this.FindResource(tint) as IBrush;
    }
}
