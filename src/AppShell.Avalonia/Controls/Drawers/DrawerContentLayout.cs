namespace AppShell.Avalonia.Controls.Drawers;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.Layout;

/// <summary>Reserve space on the content, never on a drawer measuring its own breakpoint.</summary>
internal sealed class DrawerContentLayout
{
    private Layoutable? _content;
    private Thickness _insets;
    private IDisposable? _margin;

    internal void Attach(Layoutable? content)
    {
        _margin?.Dispose();
        _margin = null;
        _content = content;
        _insets = default;
    }

    internal void Update(IReadOnlyList<DrawerPage> drawers)
    {
        if (_content is null)
        {
            return;
        }

        double left = 0, top = 0, right = 0, bottom = 0;
        for (var index = 0; index < drawers.Count; index++)
        {
            var drawer = drawers[index];
            if (!drawer.IsVisible)
            {
                continue;
            }

            var length = drawer.DisplayMode switch
            {
                SplitViewDisplayMode.Inline or SplitViewDisplayMode.CompactInline when drawer.IsOpen =>
                    drawer.DrawerLength,
                SplitViewDisplayMode.CompactInline or SplitViewDisplayMode.CompactOverlay =>
                    drawer.CompactDrawerLength,
                _ => 0
            };

            switch (drawer.DrawerPlacement)
            {
                case DrawerPlacement.Left:
                    left = Math.Max(left, length);
                    break;
                case DrawerPlacement.Right:
                    right = Math.Max(right, length);
                    break;
                case DrawerPlacement.Top:
                    top = Math.Max(top, length);
                    break;
                case DrawerPlacement.Bottom:
                    bottom = Math.Max(bottom, length);
                    break;
            }
        }

        var insets = new Thickness(left, top, right, bottom);
        if (insets == _insets)
        {
            return;
        }

        _insets = insets;
        _margin?.Dispose();
        _margin = insets == default
            ? null
            : _content.SetValue(Layoutable.MarginProperty, insets, BindingPriority.Template);
    }
}
