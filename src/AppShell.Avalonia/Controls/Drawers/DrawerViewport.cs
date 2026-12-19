namespace AppShell.Avalonia.Controls.Drawers;

using global::Avalonia;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;

/// <summary>Tracks the rectangular drawer viewport between a custom template and its shell.</summary>
internal sealed class DrawerViewport
{
    private readonly AppShell _shell;
    private readonly EventHandler _changed;
    private readonly List<Visual> _path = [];

    internal DrawerViewport(AppShell shell, EventHandler changed)
    {
        _shell = shell;
        _changed = changed;
    }

    internal void Observe(Visual? drawer)
    {
        foreach (var visual in _path)
        {
            visual.PropertyChanged -= OnPropertyChanged;
            Unsubscribe(visual.Clip);
            Unsubscribe(visual.RenderTransform);
        }

        _path.Clear();
        for (var current = drawer; current is not null && current != _shell; current = current.GetVisualParent())
        {
            _path.Add(current);
            current.PropertyChanged += OnPropertyChanged;
            Subscribe(current.Clip);
            Subscribe(current.RenderTransform);
        }
    }

    internal Rect? VisibleBounds()
    {
        var visible = new Rect(_shell.Bounds.Size);
        foreach (var node in _path)
        {
            if (!node.IsVisible)
            {
                return null;
            }

            var clip = node.Clip;
            if (node != _path[0] && !node.ClipToBounds && clip is null)
            {
                continue;
            }

            if (node.TransformToVisual(_shell) is not { } transform)
            {
                return null;
            }

            if (node == _path[0] || node.ClipToBounds)
            {
                visible = visible.Intersect(new Rect(node.Bounds.Size).TransformToAABB(transform));
            }

            if (clip is not null)
            {
                visible = visible.Intersect(clip.Bounds.TransformToAABB(transform));
            }
        }

        return visible;
    }

    private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        // Transforms and clips can change without scheduling layout.
        if (args.Property == Visual.RenderTransformProperty || args.Property == Visual.ClipProperty)
        {
            Unsubscribe(args.OldValue);
            Subscribe(args.NewValue);
        }
        else if (args.Property != Visual.HasMirrorTransformProperty &&
                 args.Property != Visual.RenderTransformOriginProperty &&
                 args.Property != Visual.ClipToBoundsProperty &&
                 args.Property != Visual.IsVisibleProperty && args.Property != Visual.BoundsProperty)
        {
            return;
        }

        _changed(sender, args);
    }

    private void Subscribe(object? value)
    {
        if (value is IMutableTransform transform)
        {
            transform.Changed += _changed;
        }
        else if (value is Geometry clip)
        {
            clip.Changed += _changed;
        }
    }

    private void Unsubscribe(object? value)
    {
        if (value is IMutableTransform transform)
        {
            transform.Changed -= _changed;
        }
        else if (value is Geometry clip)
        {
            clip.Changed -= _changed;
        }
    }
}
