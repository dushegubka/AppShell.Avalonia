namespace AppShell.Avalonia.Meridian.Controls;

using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::AppShell.Avalonia.Meridian.ViewModels;
using global::AppShell.Avalonia.Meridian.ViewModels.Timeline;

public sealed partial class GanttView : UserControl
{
    public GanttView()
    {
        InitializeComponent();
    }

    private double _start;
    private TimelineViewModel? _gesture;

    protected override void OnUnloaded(global::Avalonia.Interactivity.RoutedEventArgs e)
    {
        _gesture?.EndDrag();
        _gesture = null;
        base.OnUnloaded(e);
    }

    private const string DropFormat = "{0}  →  {1}";

    private void PlotResized(object? sender, SizeChangedEventArgs args)
    {
        if (DataContext is WorkspaceViewModel desk)
        {
            desk.Timeline.Resize(args.NewSize.Width);
        }
    }

    private void StartDrag(object? sender, VectorEventArgs args)
    {
        _gesture = (DataContext as WorkspaceViewModel)?.Timeline;
        _gesture?.BeginDrag();
        _start = args.Vector.Y;
        Ghost.IsVisible = false;
    }

    private void UpdateDrag(object? sender, VectorEventArgs args)
    {
        if (sender is not Control { DataContext: Block block } ||
            DataContext is not WorkspaceViewModel desk)
        {
            return;
        }

        const int LaneHeight = TimelineViewModel.LaneHeight;
        var shift = (int)Math.Round(args.Vector.Y / LaneHeight, MidpointRounding.AwayFromZero);
        var index = (int)block.Flight.Gate + shift;
        Ghost.IsVisible = shift != 0 && index >= 0 && index < desk.Timeline.Gates.Count;
        if (Ghost.IsVisible)
        {
            DropCaption.Text = string.Format(DropFormat, block.Flight.Code, desk.Timeline.Gates[index]);
            Ghost.Width = block.Width;
            Canvas.SetLeft(Ghost, block.X);
            Canvas.SetTop(Ghost, block.Y + 28 + shift * LaneHeight);
        }
    }

    private async void Drop(object? sender, VectorEventArgs args)
    {
        Ghost.IsVisible = false;
        var source = (sender as Control)?.DataContext as Block;
        var timeline = _gesture;
        _gesture = null;
        timeline?.EndDrag();
        if (source is { } block && timeline is not null)
        {
            try
            {
                await timeline.Drop(block.Flight, args.Vector.Y - _start);
            }
            catch (Exception error)
            {
                System.Diagnostics.Trace.TraceError(error.ToString());
            }
        }
    }
}
