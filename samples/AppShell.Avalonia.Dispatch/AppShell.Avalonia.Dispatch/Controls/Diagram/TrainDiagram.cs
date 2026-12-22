namespace AppShell.Avalonia.Dispatch.Controls.Diagram;

using System.ComponentModel;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Media;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Dispatch.ViewModels.Desk;

/// <summary>Time–distance plot. The native buttons in the train list provide its keyboard equivalent.</summary>
public sealed class TrainDiagram : Control
{
    private ScheduleViewModel? _schedule;
    private int? _hovered;
    private Cursor? _hand;
    private Point? _pressed;
    private readonly Dictionary<int, Rect> _labels = [];
    private readonly List<Rect> _occupied = [];

    public TrainDiagram()
    {
        ClipToBounds = true;
        DataContextChanged += (_, _) =>
        {
            if (this.IsAttachedToVisualTree())
            {
                Observe(DataContext as DeskViewModel);
            }
        };
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Observe(DataContext as DeskViewModel);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Observe(null);
        Cursor = null;
        _hand?.Dispose();
        _hand = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void Observe(DeskViewModel? desk)
    {
        if (_schedule is not null)
        {
            _schedule.PropertyChanged -= OnScheduleChanged;
        }

        _schedule = desk?.Schedule;
        if (_schedule is not null)
        {
            _schedule.PropertyChanged += OnScheduleChanged;
        }

        InvalidateVisual();
    }

    private void OnScheduleChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ScheduleViewModel.Rows) or nameof(ScheduleViewModel.WindowStart))
        {
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (_schedule is null || Bounds.Width < 140 || Bounds.Height < 84)
        {
            return;
        }

        var scale = Scale(_schedule);
        _labels.Clear();
        _occupied.Clear();
        var drawing = new DiagramDrawing(this, context, scale, _occupied);
        drawing.DrawGrid(_schedule.Now);
        var rows = _schedule.Rows;
        TrainRun? selected = null;
        foreach (var row in rows)
        {
            if (row.Selected)
            {
                selected = row.Run;
            }
            else
            {
                drawing.DrawTrain(row.Run, _schedule.Now, false, row.Run.Number == _hovered);
            }
        }

        if (selected is not null)
        {
            drawing.DrawTrain(selected, _schedule.Now, true, true);
            RegisterLabel(drawing, selected, true);
        }

        foreach (var row in rows)
        {
            if (!row.Selected)
            {
                RegisterLabel(drawing, row.Run, false);
            }
        }
    }

    private DiagramScale Scale(ScheduleViewModel schedule) =>
        new(Bounds.Size, schedule.WindowStart, schedule.VisibleMinutes);

    private void RegisterLabel(DiagramDrawing drawing, TrainRun run, bool selected)
    {
        if (drawing.DrawLabel(run, selected) is { } bounds)
        {
            _labels[run.Number] = bounds;
        }
    }

    private TrainRun? Hit(Point point)
    {
        if (_schedule is null)
        {
            return null;
        }

        var scale = Scale(_schedule);
        foreach (var row in _schedule.Rows)
        {
            if (_labels.TryGetValue(row.Run.Number, out var label) && label.Contains(point))
            {
                return row.Run;
            }
        }

        return scale.Closest(_schedule.VisibleRuns, point, scale.Compact ? 10 : 6);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var run = Hit(e.GetPosition(this));
        if (_hovered != run?.Number)
        {
            _hovered = run?.Number;
            Cursor = run is null ? null : _hand ??= new Cursor(StandardCursorType.Hand);
            InvalidateVisual();
        }
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _hovered = null;
        _pressed = null;
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _pressed = e.GetPosition(this);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        var start = _pressed;
        _pressed = null;
        var point = e.GetPosition(this);
        if (start is { } origin && Math.Abs(point.X - origin.X) < 10 && Math.Abs(point.Y - origin.Y) < 10 &&
            DataContext is DeskViewModel desk &&
            Hit(point) is { } train && desk.OpenRunCommand.CanExecute(train))
        {
            desk.OpenRunCommand.Execute(train);
            e.Handled = true;
        }
    }
}
