namespace AppShell.Avalonia.Orbita.Views;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;

public sealed partial class PanelPage : UserControl
{
    private const double PanelX = 1437;
    private const double PanelY = 346;

    public PanelPage()
    {
        InitializeComponent();
    }

    private void FramePanel(object? sender, SizeChangedEventArgs args)
    {
        var size = args.NewSize;
        var compact = size.Width < 800;
        var scale = compact ? size.Width / 790 : Math.Min(size.Width / 920, size.Height / 595);
        var x = compact ? size.Width * 0.62 : Math.Min(size.Width * 0.49, size.Width - 462);
        var y = size.Height * (compact ? 0.26 : 0.45);
        var anchorX = size.Width - 222;
        var anchorY = Math.Max(0, (size.Height - 534) / 2);
        // Keep the native flyout aligned with the leader's endpoint so the selected panel stays visible.
        Canvas.SetLeft(Anchor, anchorX);
        Canvas.SetTop(Anchor, anchorY);
        Connector.Points = compact ? [] : [new Point(x, y), new Point(anchorX, y), new Point(anchorX, anchorY + 10)];
        AssemblyView.RenderTransform = new MatrixTransform(
            Matrix.CreateTranslation(-PanelX, -PanelY) * Matrix.CreateRotation(-Math.PI / 5.6) *
            Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(x, y));
        Canvas.SetLeft(Pin, x - 21);
        Canvas.SetTop(Pin, y - 21);
    }
}
