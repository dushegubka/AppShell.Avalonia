namespace AppShell.Avalonia.Navigation.Panes;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;

internal sealed class PaneHost : AvaloniaObject
{
    private const string DuplicatePrimary = "Only one child of a panel can be the primary pane.";
    private const string InvalidPrimary = "The primary pane must remain available and cannot have a width threshold.";
    private const string ConflictingBindings = "Use either Pane or PaneColumn.Pane on a child, not both.";

    private static readonly AttachedProperty<PaneHost?> _hostProperty =
        AvaloniaProperty.RegisterAttached<PaneHost, Panel, PaneHost?>("Host");

    private readonly PaneGroup _group;
    private readonly Panel _panel;
    private readonly List<Visual> _path = [];
    private PaneBackCommand? _parent;
    private Control? _primary;
    private int _count;

    private PaneHost(Panel panel)
    {
        _panel = panel;
        _group = new PaneGroup(this);
        _group.SetWidth(panel.Bounds.Width);
        panel.SetValue(_hostProperty, this);
        panel.SetValue(Pane.GroupProperty, _group);
        panel.SizeChanged += Resized;
        panel.AttachedToVisualTree += Attached;
        panel.DetachedFromVisualTree += Detached;
        if (panel.IsAttachedToVisualTree())
        {
            ConnectParent();
        }
    }

    internal PaneBackCommand Back => _group.Back;
    internal bool IsVisible => _panel.IsAttachedToVisualTree() && _panel.IsEffectivelyVisible;
    internal bool HasPrimary => _primary is not null;

    internal void Activate() => _parent?.Activate(this);

    private void Attached(object? sender, VisualTreeAttachmentEventArgs args) => ConnectParent();

    private void ConnectParent()
    {
        // A parent group may be added after this panel is already visible.
        for (Visual? node = _panel; node is not null and not Page; node = node.GetVisualParent())
        {
            _path.Add(node);
            node.PropertyChanged += PathChanged;
        }

        UpdateParent();
        Back.Refresh();
    }

    private void PathChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == _hostProperty)
        {
            UpdateParent();
        }
        else if (args.Property == Visual.IsVisibleProperty)
        {
            Back.Refresh();
        }
    }

    private void UpdateParent()
    {
        PaneBackCommand? next = null;
        for (var index = 1; index < _path.Count; index++)
        {
            if (_path[index] is Panel panel && panel.GetValue(_hostProperty) is { } parent)
            {
                next = parent.Back;
                break;
            }
        }

        if (next != _parent)
        {
            _parent?.Unregister(this);
            _parent = next;
            _parent?.Register(this);
        }
    }

    private void Detached(object? sender, VisualTreeAttachmentEventArgs args) => DisconnectParent();

    private void DisconnectParent()
    {
        foreach (var node in _path)
        {
            node.PropertyChanged -= PathChanged;
        }

        _path.Clear();
        _parent?.Unregister(this);
        _parent = null;
        Back.Refresh();
    }

    private void Resized(object? sender, SizeChangedEventArgs args) => _group.SetWidth(args.NewSize.Width);

    internal static void Register(Panel panel, Control child)
    {
        if (PaneColumn.GetPane(child) is not null)
        {
            throw new InvalidOperationException(ConflictingBindings);
        }

        var width = Pane.GetMinSharedWidth(child);
        if (Pane.GetIsPrimary(child) && (width.HasValue || !Pane.GetIsAvailable(child)))
        {
            throw new InvalidOperationException(InvalidPrimary);
        }

        var host = panel.GetValue(_hostProperty) ?? new PaneHost(panel);
        NavigationPane state;
        if (width is { } threshold)
        {
            state = host._group.AddPane(threshold);
            state.SetAvailable(Pane.GetIsAvailable(child));
        }
        else
        {
            if (host._primary is not null)
            {
                throw new InvalidOperationException(DuplicatePrimary);
            }

            host._primary = child;
            state = host._group.AttachPrimary();
        }

        state.Element = child;
        host._count++;
        child.SetValue(Pane.StateProperty, state);
        PaneColumn.SetPane(child, state);
        host._group.Update();
        if (Pane.GetSelectOnChange(child) is not null)
        {
            state.Select();
        }
    }

    internal static void Unregister(Panel panel, Control child)
    {
        if (panel.GetValue(_hostProperty) is not { } host || host._group.FindChild(child) is not { } state)
        {
            return;
        }

        child.ClearValue(Pane.StateProperty);
        child.ClearValue(PaneColumn.PaneProperty);
        if (host._primary == child)
        {
            host._primary = null;
        }

        host._group.Remove(state);

        if (--host._count == 0)
        {
            host.DisconnectParent();
            panel.AttachedToVisualTree -= host.Attached;
            panel.DetachedFromVisualTree -= host.Detached;
            panel.SizeChanged -= host.Resized;
            panel.ClearValue(Pane.GroupProperty);
            panel.ClearValue(_hostProperty);
        }
    }
}
