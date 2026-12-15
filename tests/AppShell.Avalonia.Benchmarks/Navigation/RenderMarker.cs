namespace AppShell.Avalonia.Benchmarks.Navigation;

using global::Avalonia.Controls;
using global::Avalonia.Media;

/// <summary>Marks the start of drawing the confirmed destination, before the compositor presents it.</summary>
internal sealed class RenderMarker : Decorator
{
    private readonly Action<RenderMarker> _draw;

    public RenderMarker(string label, Action<RenderMarker> draw)
    {
        Child = new TextBlock { Text = label };
        _draw = draw;
    }

    public override void Render(DrawingContext context)
    {
        _draw(this);
        base.Render(context);
    }
}
