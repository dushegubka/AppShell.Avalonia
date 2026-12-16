namespace AppShell.Avalonia.Patchbay.Controls;

using System.ComponentModel;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Patchbay.Controls.Artwork;
using global::AppShell.Avalonia.Patchbay.ViewModels;

public sealed partial class PatchScene : UserControl
{
    private const string ScaleFormat = "{0:0} %";
    private readonly CableLayer _cables;
    private MainViewModel? _desk;
    private bool _queued;
    private double _scale = 1;
    private GridLength _westWidth = new(1, GridUnitType.Star);
    private GridLength _eastWidth = new(1, GridUnitType.Star);

    public PatchScene()
    {
        InitializeComponent();
        _cables = new CableLayer(Wires);
        Viewport.SizeChanged += (_, _) => Resize();
        West.SizeChanged += (_, _) => QueueRender();
        East.SizeChanged += (_, _) => QueueRender();
        DataContextChanged += (_, _) => Bind();
        Stage.PointerMoved += (_, args) => _cables.Follow(args.GetPosition(Wires));
        Stage.PointerExited += (_, _) => _cables.HideTail();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Bind();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Unbind();
        base.OnDetachedFromVisualTree(e);
    }

    private void Bind()
    {
        Unbind();
        if (DataContext is MainViewModel model && TopLevel.GetTopLevel(this) is not null)
        {
            _desk = model;
            model.LayoutChanged += Changed;
            model.PropertyChanged += ModelChanged;
            ArrangePanes();
        }
    }

    private void Unbind()
    {
        if (_desk is not null)
        {
            _desk.LayoutChanged -= Changed;
            _desk.PropertyChanged -= ModelChanged;
            _desk = null;
        }
    }

    private void ModelChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(MainViewModel.Compact) or nameof(MainViewModel.RightActive))
        {
            ArrangePanes();
        }
    }

    private void Changed(object? sender, EventArgs args) => QueueRender();

    private void ArrangePanes()
    {
        if (_desk is null)
        {
            return;
        }

        var compact = _desk.Compact;
        West.IsVisible = !compact || !_desk.RightActive;
        East.IsVisible = !compact || _desk.RightActive;
        Divider.IsVisible = !compact;
        var columns = Stage.ColumnDefinitions;
        columns[0].MinWidth = columns[2].MinWidth = compact ? 0 : 286;
        if (compact && columns[1].Width.Value != 0)
        {
            _westWidth = columns[0].Width;
            _eastWidth = columns[2].Width;
        }

        if (compact || columns[1].Width.Value == 0)
        {
            columns[0].Width = West.IsVisible ? _westWidth : new GridLength(0);
            columns[2].Width = East.IsVisible ? _eastWidth : new GridLength(0);
            columns[1].Width = new GridLength(compact ? 0 : 150);
        }

        West.Margin = compact ? new Thickness(10, 10, 10, 0) : new Thickness(15, 12, 4, 0);
        East.Margin = compact ? new Thickness(10, 10, 10, 0) : new Thickness(4, 12, 15, 0);
        Resize();
    }

    private void Enlarge(object? sender, RoutedEventArgs args) => Zoom(0.25);
    private void Reduce(object? sender, RoutedEventArgs args) => Zoom(-0.25);
    private void Fit(object? sender, RoutedEventArgs args) => Zoom(1 - _scale);

    private void Zoom(double delta)
    {
        _scale = Math.Clamp(_scale + delta, 1, 2.5);
        Resize();
    }

    private void Resize()
    {
        if (Viewport.Bounds.Width < 1 || Viewport.Bounds.Height < 1)
        {
            return;
        }

        Stage.Width = Math.Floor(Viewport.Bounds.Width * _scale);
        Stage.Height = Math.Floor(Viewport.Bounds.Height * _scale);
        ZoomOut.IsEnabled = _scale > 1;
        ZoomIn.IsEnabled = _scale < 2.5;
        ScaleLabel.Content = string.Format(ScaleFormat, _scale * 100);
        QueueRender();
    }

    private void QueueRender()
    {
        if (_queued)
        {
            return;
        }

        _queued = true;
        Dispatcher.UIThread.Post(() =>
        {
            _queued = false;
            if (_desk is { } desk)
            {
                _cables.Render(desk, West, East);
            }
        }, DispatcherPriority.Loaded);
    }
}
