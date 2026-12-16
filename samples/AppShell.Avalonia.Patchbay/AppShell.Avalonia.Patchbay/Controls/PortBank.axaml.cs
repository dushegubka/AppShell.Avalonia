namespace AppShell.Avalonia.Patchbay.Controls;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Patchbay.ViewModels.Racks;

public sealed partial class PortBank : UserControl
{
    private const double DragDistance = 6;

    private static readonly DataFormat<PortDrag> _format =
        DataFormat.CreateInProcessFormat<PortDrag>(nameof(PortDrag));

    private PointerPressedEventArgs? _press;
    private Point _origin;
    private PortDrag? _drag;

    public PortBank()
    {
        InitializeComponent();
        AddHandler(PointerPressedEvent, Press, RoutingStrategies.Tunnel);
        AddHandler(PointerMovedEvent, Move, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, Release, RoutingStrategies.Tunnel);
        DragDrop.SetAllowDrop(this, true);
        DragDrop.AddDragOverHandler(this, DragOver);
        DragDrop.AddDropHandler(this, Drop);
    }

    private static PortViewModel? Hit(object? source) =>
        (source as Visual)?.FindAncestorOfType<Button>(includeSelf: true)?.DataContext as PortViewModel;

    private void Press(object? sender, PointerPressedEventArgs args)
    {
        _press = null;
        _drag = null;
        if (args.Pointer.Type != PointerType.Mouse || !args.GetCurrentPoint(this).Properties.IsLeftButtonPressed ||
            DataContext is not ModuleViewModel module || Hit(args.Source) is not { } port)
        {
            return;
        }

        var board = module.Owner.Desk.Board;
        if (!board.Picking && !board.Previewing)
        {
            _press = args;
            _origin = args.GetPosition(this);
            _drag = new PortDrag(port.Id, board.Version);
        }
    }

    private void Release(object? sender, PointerReleasedEventArgs args)
    {
        _press = null;
        _drag = null;
    }

    private async void Move(object? sender, PointerEventArgs args)
    {
        var delta = args.GetPosition(this) - _origin;
        if (_press is not { } press || _drag is not { } origin || press.Pointer != args.Pointer ||
            !args.GetCurrentPoint(this).Properties.IsLeftButtonPressed ||
            delta.X * delta.X + delta.Y * delta.Y < DragDistance * DragDistance)
        {
            return;
        }

        _press = null;
        _drag = null;
        try
        {
            var data = new DataTransfer();
            data.Add(DataTransferItem.Create(_format, origin));
            await DragDrop.DoDragDropAsync(press, data, DragDropEffects.Move);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Trace.TraceError(exception.ToString());
        }
    }

    private void DragOver(object? sender, DragEventArgs args)
    {
        args.DragEffects = args.DataTransfer.Formats.Contains(_format) && Hit(args.Source) is { Lit: false }
            ? DragDropEffects.Move
            : DragDropEffects.None;
        args.Handled = true;
    }

    private void Drop(object? sender, DragEventArgs args)
    {
        args.DragEffects = DragDropEffects.None;
        if (DataContext is ModuleViewModel module && Hit(args.Source) is { } target &&
            args.DataTransfer.TryGetValue(_format) is { } drag &&
            module.Owner.Desk.Board.Drop(drag.Source, target.Id, drag.Version))
        {
            module.Owner.Desk.Focus(module.Owner);
            args.DragEffects = DragDropEffects.Move;
        }

        args.Handled = true;
    }
}
