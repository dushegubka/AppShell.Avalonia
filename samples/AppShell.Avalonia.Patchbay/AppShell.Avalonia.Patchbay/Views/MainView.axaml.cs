namespace AppShell.Avalonia.Patchbay.Views;

using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Patchbay.Composition;

public sealed partial class MainView : UserControl
{
    private readonly Workspace _workspace;
    private double _dockWidth = 340;

    public MainView() : this(Workspace.Create())
    {
    }

    public MainView(Workspace workspace)
    {
        _workspace = workspace;
        InitializeComponent();
        Shell.Session = workspace.Session;
        Layers.Session = workspace.Session;
        DataContext = workspace.Model;
        SizeChanged += OnResized;
        workspace.Model.PropertyChanged += LayoutChanged;
        DetachedFromVisualTree += Release;
    }

    private void OnResized(object? sender, SizeChangedEventArgs args)
    {
        _workspace.Model.Resize(args.NewSize.Width);
        // Keep the footer inside the visible sheet even when its outer scroll viewer measures at infinity.
        const double SurfaceAllowance = 112;
        const double SheetContentLimit = 620;
        Resources["Patchbay.ToolHeight"] = _workspace.Model.Docked
            ? double.PositiveInfinity
            : Math.Clamp(args.NewSize.Height - SurfaceAllowance, 180, SheetContentLimit);
        UpdateDock();
    }

    private void LayoutChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(_workspace.Model.ShowPanel))
        {
            UpdateDock();
        }
    }

    private void UpdateDock()
    {
        if (InspectorDock.Parent is Grid grid)
        {
            var dock = grid.ColumnDefinitions[3];
            dock.MinWidth = _workspace.Model.ShowPanel ? 308 : 0;
            dock.MaxWidth = 480;
            if (!_workspace.Model.ShowPanel)
            {
                if (dock.Width.IsAbsolute && dock.Width.Value > 0)
                {
                    _dockWidth = dock.Width.Value;
                }

                dock.Width = new GridLength(0);
            }
            else if (dock.Width.IsAuto || dock.Width.Value == 0)
            {
                dock.Width = new GridLength(_dockWidth);
            }
        }
    }

    private async void Release(object? sender, VisualTreeAttachmentEventArgs args)
    {
        DetachedFromVisualTree -= Release;
        SizeChanged -= OnResized;
        _workspace.Model.PropertyChanged -= LayoutChanged;
        try
        {
            await _workspace.DisposeAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Trace.TraceError(exception.ToString());
        }
    }
}
