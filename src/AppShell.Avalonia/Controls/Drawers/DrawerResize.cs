namespace AppShell.Avalonia.Controls.Drawers;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;

/// <summary>Translate native Thumb deltas into the drawer's length along its placement axis.</summary>
internal sealed class DrawerResize : IDisposable
{
    private const double KeyboardStep = 12;
    private readonly DrawerPage _drawer;
    private readonly DrawerLayoutController _owner;
    private double _start;
    private bool _dragging;
    private double _initialLength;

    internal DrawerResize(DrawerPage drawer, DrawerLayoutController owner)
    {
        _drawer = drawer;
        _owner = owner;
        drawer.AddHandler(Thumb.DragStartedEvent, Begin);
        drawer.AddHandler(Thumb.DragDeltaEvent, Move);
        drawer.AddHandler(Thumb.DragCompletedEvent, End);
        drawer.AddHandler(InputElement.KeyDownEvent, OnKeyDown);
    }

    private bool IsHandle(RoutedEventArgs args) =>
        args.Source is Thumb { Name: "PART_DrawerResize" } thumb && thumb.TemplatedParent == _drawer;

    private bool Horizontal => _drawer.DrawerPlacement is DrawerPlacement.Left or DrawerPlacement.Right;

    private void Begin(object? sender, VectorEventArgs args)
    {
        if (IsHandle(args) && args.Source is Thumb thumb && thumb.TranslatePoint(default, _drawer) is { } origin)
        {
            _start = Horizontal ? origin.X : origin.Y;
            _initialLength = _drawer.DrawerLength;
            _dragging = true;
            args.Handled = true;
        }
    }

    private void Move(object? sender, VectorEventArgs args)
    {
        if (_dragging && IsHandle(args) && args.Source is Thumb thumb &&
            thumb.TranslatePoint(default, _drawer) is { } origin)
        {
            var position = Horizontal ? origin.X + args.Vector.X : origin.Y + args.Vector.Y;
            Resize(_initialLength, position - _start);
            args.Handled = true;
        }
    }

    internal void Cancel() => _dragging = false;

    private void End(object? sender, VectorEventArgs args)
    {
        if (IsHandle(args))
        {
            Cancel();
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs args)
    {
        if (!IsHandle(args))
        {
            return;
        }

        var amount = args.Key switch
        {
            Key.Up when !Horizontal => -KeyboardStep,
            Key.Down when !Horizontal => KeyboardStep,
            Key.Left when Horizontal => -KeyboardStep,
            Key.Right when Horizontal => KeyboardStep,
            _ => 0
        };
        if (amount != 0)
        {
            Resize(_drawer.DrawerLength, amount);
            args.Handled = true;
        }
    }

    private void Resize(double current, double delta)
    {
        var limit = Horizontal ? _drawer.Bounds.Width : _drawer.Bounds.Height;
        var reverse = _drawer.DrawerPlacement is DrawerPlacement.Right or DrawerPlacement.Bottom;
        _owner.Resize(Math.Clamp(Math.Min(current, limit) + (reverse ? -delta : delta), Math.Min(KeyboardStep, limit),
            limit));
    }

    public void Dispose()
    {
        _drawer.RemoveHandler(Thumb.DragStartedEvent, Begin);
        _drawer.RemoveHandler(Thumb.DragDeltaEvent, Move);
        _drawer.RemoveHandler(Thumb.DragCompletedEvent, End);
        _drawer.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
    }
}
