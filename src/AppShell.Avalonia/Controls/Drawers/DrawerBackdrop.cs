namespace AppShell.Avalonia.Controls.Drawers;

using global::Avalonia;
using global::Avalonia.Collections;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;

/// <summary>Extends the native drawer backdrop only into the uncovered part of this shell.</summary>
internal sealed class DrawerBackdrop
{
    private readonly AppShell _shell;
    private readonly DrawerViewport _viewport;
    private readonly IAvaloniaList<Visual> _children;
    private readonly Canvas _frame = new() { ZIndex = int.MaxValue };
    private readonly Border _top = new();
    private readonly Border _bottom = new();
    private readonly Border _left = new();
    private readonly Border _right = new();
    private DrawerPage? _owner;
    private IDisposable? _direction;
    private Rect _covered;
    private Size _size;

    internal DrawerBackdrop(AppShell shell, IAvaloniaList<Visual> children)
    {
        _shell = shell;
        _children = children;
        _viewport = new DrawerViewport(shell, Arrange);
        _frame.AttachedToVisualTree += (_, _) =>
        {
            _viewport.Observe(_owner);
            Arrange(null, EventArgs.Empty);
        };
        _frame.DetachedFromVisualTree += (_, _) => _viewport.Observe(null);
        _frame.PointerReleased += OnReleased;
        _frame.Children.Add(_top);
        _frame.Children.Add(_bottom);
        _frame.Children.Add(_left);
        _frame.Children.Add(_right);
    }

    internal void Update(DrawerPage? drawer)
    {
        var brush = drawer?.BackdropBrush;
        if (ReferenceEquals(_owner, drawer) && ReferenceEquals(_top.Background, brush))
        {
            return;
        }

        var previous = _owner;
        _owner = drawer;
        _top.Background = brush;
        _bottom.Background = brush;
        _left.Background = brush;
        _right.Background = brush;
        if (drawer is null)
        {
            _shell.SizeChanged -= Arrange;
            _direction?.Dispose();
            _direction = null;
            _children.Remove(_frame);
            return;
        }

        if (previous is null)
        {
            // Visual-only children do not inherit the logical parent's direction.
            _direction = _frame.Bind(Visual.FlowDirectionProperty, _shell.GetObservable(Visual.FlowDirectionProperty));
            _children.Add(_frame);
            _shell.SizeChanged += Arrange;
        }
        else if (previous != drawer && _frame.IsAttachedToVisualTree())
        {
            _viewport.Observe(drawer);
        }

        Arrange(null, EventArgs.Empty);
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs args)
    {
        // SplitView also observes release at the window. Consume this gesture once, even if Closing vetoes it.
        args.Handled = true;
        _owner?.SetCurrentValue(DrawerPage.IsOpenProperty, false);
    }

    private void Arrange(object? sender, EventArgs args)
    {
        if (_viewport.VisibleBounds() is not { } covered)
        {
            _frame.IsVisible = false;
            return;
        }

        var size = _shell.Bounds.Size;
        _frame.IsVisible = covered != new Rect(size);
        if (!_frame.IsVisible || (_frame.IsArrangeValid && _size == size && _covered == covered))
        {
            return;
        }

        _size = size;
        _covered = covered;
        Place(_top, 0, 0, size.Width, covered.Top);
        Place(_bottom, 0, covered.Bottom, size.Width, size.Height - covered.Bottom);
        Place(_left, 0, covered.Top, covered.Left, covered.Height);
        Place(_right, covered.Right, covered.Top, size.Width - covered.Right, covered.Height);
        _frame.Measure(size);
        _frame.Arrange(new Rect(size));
    }

    private static void Place(Border region, double x, double y, double width, double height)
    {
        region.IsVisible = width > 0 && height > 0;
        if (region.IsVisible)
        {
            Canvas.SetLeft(region, x);
            Canvas.SetTop(region, y);
            region.Width = width;
            region.Height = height;
        }
    }
}
