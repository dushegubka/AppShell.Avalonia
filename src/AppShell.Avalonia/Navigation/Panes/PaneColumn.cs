namespace AppShell.Avalonia.Navigation.Panes;

using System.ComponentModel;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Data;
using global::Avalonia.VisualTree;

/// <summary>Bind Pane on the direct child of a Grid. Its column keeps its shared size across collapses.
/// Each pane must occupy its own column. Splitters belong in separate Auto columns.</summary>
public sealed class PaneColumn : AvaloniaObject
{
    public static readonly AttachedProperty<NavigationPane?> PaneProperty =
        AvaloniaProperty.RegisterAttached<PaneColumn, Control, NavigationPane?>("Pane");

    private static readonly AttachedProperty<PaneColumn?> _stateProperty =
        AvaloniaProperty.RegisterAttached<PaneColumn, Control, PaneColumn?>("State");

    private readonly Control _child;
    private readonly NavigationPane _pane;
    private Grid? _grid;
    private ColumnDefinition? _column;
    private IDisposable? _width;
    private IDisposable? _min;
    private IDisposable? _max;
    private bool _expanded;
    private IDisposable? _hidden;

    static PaneColumn()
    {
        PaneProperty.Changed.AddClassHandler<Control>(OnChanged);
    }

    private PaneColumn(Control child, NavigationPane pane)
    {
        _child = child;
        _pane = pane;
        child.AttachedToVisualTree += Attach;
        child.DetachedFromVisualTree += Detach;
        if (child.IsAttachedToVisualTree())
        {
            Connect();
        }
    }

    public static NavigationPane? GetPane(Control element) => element.GetValue(PaneProperty);

    public static void SetPane(Control element, NavigationPane? value) => element.SetValue(PaneProperty, value);

    private static void OnChanged(Control child, AvaloniaPropertyChangedEventArgs args)
    {
        if (child.GetValue(_stateProperty) is { } previous)
        {
            child.AttachedToVisualTree -= previous.Attach;
            child.DetachedFromVisualTree -= previous.Detach;
            previous.Disconnect();
        }

        child.SetValue(_stateProperty, GetPane(child) is { } pane ? new PaneColumn(child, pane) : null);
    }

    private void Attach(object? sender, VisualTreeAttachmentEventArgs args) => Connect();

    private void Detach(object? sender, VisualTreeAttachmentEventArgs args) => Disconnect();

    private void Connect()
    {
        if (_child.GetVisualParent() is Grid grid)
        {
            _grid = grid;
            _child.PropertyChanged += ColumnChanged;
            grid.LayoutUpdated += LayoutUpdated;
            ResolveColumn();
        }

        _pane.PropertyChanged += LayoutChanged;
        Apply();
    }

    private void ColumnChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == Grid.ColumnProperty && ResolveColumn())
        {
            Apply();
        }
    }

    // ColumnDefinitions is a CLR property. Assigning a new collection does not raise PropertyChanged.
    private void LayoutUpdated(object? sender, EventArgs args)
    {
        if (ResolveColumn())
        {
            Apply();
        }
    }

    private bool ResolveColumn()
    {
        var index = Grid.GetColumn(_child);
        var columns = _grid?.ColumnDefinitions;
        var current = columns is not null && index < columns.Count ? columns[index] : null;
        if (ReferenceEquals(_column, current))
        {
            return false;
        }

        Restore();
        _column = current;
        return true;
    }

    private void LayoutChanged(object? sender, PropertyChangedEventArgs args) => Apply();

    internal static void Refresh(Control child) => child.GetValue(_stateProperty)?.Apply();

    private void Apply()
    {
        // Overlay only the collapsed state. Local bindings remain active underneath.
        if (_pane.IsVisible)
        {
            Show();
        }
        else if (_pane.Element is null || _child.IsVisible)
        {
            // Leave an already hidden declarative child unmasked so a binding can re-enable Back.
            _hidden ??= _child.SetValue(Visual.IsVisibleProperty, false, BindingPriority.Animation);
        }

        if (_column is not { } column)
        {
            return;
        }

        if (_pane.IsShared)
        {
            Restore();
            return;
        }

        // Keep bindings and GridSplitter updates on the original definition while overriding layout.
        _min ??= column.SetValue(ColumnDefinition.MinWidthProperty, 0d, BindingPriority.Animation);
        _max ??= column.SetValue(ColumnDefinition.MaxWidthProperty, double.PositiveInfinity, BindingPriority.Animation);
        if (_width is null || _expanded != _pane.IsVisible)
        {
            _expanded = _pane.IsVisible;
            var size = _expanded ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            _width?.Dispose();
            _width = column.SetValue(ColumnDefinition.WidthProperty, size, BindingPriority.Animation);
        }
    }

    private void Show()
    {
        _hidden?.Dispose();
        _hidden = null;
    }

    private void Restore()
    {
        _width?.Dispose();
        _width = null;
        _max?.Dispose();
        _max = null;
        _min?.Dispose();
        _min = null;
    }

    private void Disconnect()
    {
        if (_grid is not null)
        {
            _child.PropertyChanged -= ColumnChanged;
            _grid.LayoutUpdated -= LayoutUpdated;
            _grid = null;
        }

        _pane.PropertyChanged -= LayoutChanged;
        Restore();
        _column = null;
        Show();
    }
}
