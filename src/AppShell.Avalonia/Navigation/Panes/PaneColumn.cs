namespace AppShell.Avalonia.Navigation.Panes;

using System.ComponentModel;
using global::Avalonia;
using global::Avalonia.Controls;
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
    private ColumnDefinition? _column;
    private GridLength _width;
    private double _min;
    private double _max;
    private bool _shared;
    private readonly bool _visible;

    static PaneColumn()
    {
        PaneProperty.Changed.AddClassHandler<Control>(OnChanged);
    }

    private PaneColumn(Control child, NavigationPane pane)
    {
        _child = child;
        _pane = pane;
        _visible = child.IsVisible;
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
        if (_child.GetVisualParent() is not Grid grid || Grid.GetColumn(_child) >= grid.ColumnDefinitions.Count)
        {
            return;
        }

        _column = grid.ColumnDefinitions[Grid.GetColumn(_child)];
        _min = _column.MinWidth;
        _max = _column.MaxWidth;
        _width = _column.Width;
        _pane.PropertyChanged += LayoutChanged;
        Apply();
    }

    private void LayoutChanged(object? sender, PropertyChangedEventArgs args) => Apply();

    private void Apply()
    {
        if (_column is not { } column)
        {
            return;
        }

        if (_shared)
        {
            _width = column.Width;
        }

        _shared = _pane.IsShared;
        _child.SetCurrentValue(Visual.IsVisibleProperty, _pane.IsVisible);
        if (_shared)
        {
            Restore(column);
        }
        else
        {
            column.MinWidth = 0;
            column.MaxWidth = double.PositiveInfinity;
            column.Width = _pane.IsVisible ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        }
    }

    private void Restore(ColumnDefinition column)
    {
        column.MaxWidth = _max;
        column.MinWidth = _min;
        column.Width = _width;
    }

    private void Disconnect()
    {
        _pane.PropertyChanged -= LayoutChanged;
        if (_column is { } column && !_shared)
        {
            Restore(column);
        }

        _child.SetCurrentValue(Visual.IsVisibleProperty, _visible);
        _column = null;
        _shared = false;
    }
}
