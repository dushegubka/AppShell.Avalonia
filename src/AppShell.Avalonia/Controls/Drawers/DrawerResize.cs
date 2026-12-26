namespace AppShell.Avalonia.Controls.Drawers;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;

/// <summary>Translate native Thumb deltas into the drawer's length along its placement axis.</summary>
internal sealed class DrawerResize : IDisposable
{
    private const double KeyboardStep = 12;
    private const string HiddenIndicatorClass = "hide-resize-indicator";
    private const string InteractiveIndicatorClass = "interactive-resize-indicator";
    private readonly DrawerPage _drawer;
    private readonly DrawerLayoutController _owner;
    private readonly DrawerInputMode? _inputMode;
    private double _start;
    private bool _dragging;
    private double _initialLength;
    private double _minimumLength;

    internal DrawerResize(DrawerPage drawer, DrawerLayoutController owner, DrawerInputMode? inputMode)
    {
        _drawer = drawer;
        _owner = owner;
        _inputMode = inputMode;
        if (_inputMode is not null)
        {
            _inputMode.Changed += UpdateIndicator;
        }

        UpdateIndicator();
        drawer.AddHandler(Thumb.DragStartedEvent, Begin);
        drawer.AddHandler(Thumb.DragDeltaEvent, Move);
        drawer.AddHandler(Thumb.DragCompletedEvent, End);
        drawer.AddHandler(InputElement.KeyDownEvent, OnKeyDown);
    }

    internal void UpdateIndicator()
    {
        var mode = Drawer.GetResizeIndicator(_drawer);
        _drawer.Classes.Set(HiddenIndicatorClass, mode == DrawerResizeIndicator.Never);
        _drawer.Classes.Set(InteractiveIndicatorClass, mode == DrawerResizeIndicator.OnInteraction ||
                                                       mode == DrawerResizeIndicator.Auto && Horizontal &&
                                                       _inputMode?.IsDirect != true);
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
            _minimumLength = MinimumLength(thumb);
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
        if (!IsHandle(args) || args.Source is not Thumb thumb)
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
            _minimumLength = MinimumLength(thumb);
            Resize(_drawer.DrawerLength, amount);
            args.Handled = true;
        }
    }

    private double MinimumLength(Thumb thumb)
    {
        var length = Horizontal ? thumb.Bounds.Width : thumb.Bounds.Height;
        if (thumb.GetVisualParent() is DockPanel panel)
        {
            // The floating surface's margin and border also take space inside DrawerLength.
            var inner = Horizontal ? panel.Bounds.Width : panel.Bounds.Height;
            var visible = Math.Min(_drawer.DrawerLength, ViewportLength);
            length += Math.Max(0, visible - inner);
        }

        return Math.Max(KeyboardStep, length);
    }

    private double ViewportLength => Horizontal ? _drawer.Bounds.Width : _drawer.Bounds.Height;

    private void Resize(double current, double delta)
    {
        var limit = ViewportLength;
        var reverse = _drawer.DrawerPlacement is DrawerPlacement.Right or DrawerPlacement.Bottom;
        _owner.Resize(Math.Clamp(Math.Min(current, limit) + (reverse ? -delta : delta), Math.Min(_minimumLength, limit),
            limit));
    }

    public void Dispose()
    {
        if (_inputMode is not null)
        {
            _inputMode.Changed -= UpdateIndicator;
        }

        _drawer.Classes.Remove(HiddenIndicatorClass);
        _drawer.Classes.Remove(InteractiveIndicatorClass);
        _drawer.RemoveHandler(Thumb.DragStartedEvent, Begin);
        _drawer.RemoveHandler(Thumb.DragDeltaEvent, Move);
        _drawer.RemoveHandler(Thumb.DragCompletedEvent, End);
        _drawer.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
    }
}
