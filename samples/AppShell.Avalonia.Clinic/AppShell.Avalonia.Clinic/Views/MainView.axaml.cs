namespace AppShell.Avalonia.Clinic.Views;

using System.ComponentModel;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Clinic.Presentation;
using global::AppShell.Avalonia.Clinic.Composition;

public sealed partial class MainView : UserControl
{
    private readonly Workspace _workspace;
    private double _left = 328;
    private double _right = 376;

    public MainView() : this(Workspace.Create())
    {
    }

    public MainView(Workspace workspace)
    {
        _workspace = workspace;
        InitializeComponent();
        Shell.Session = workspace.Model.Navigation.Session;
        Layers.Session = workspace.Model.Navigation.Session;
        DataContext = workspace.Model;
        workspace.Model.PropertyChanged += ModelChanged;
        SizeChanged += Resized;
        Loaded += Start;
        DetachedFromVisualTree += Release;
    }

    private async void Start(object? sender, RoutedEventArgs args)
    {
        Loaded -= Start;
        if (TopLevel.GetTopLevel(this) is { StorageProvider.CanSave: true } host)
        {
            _workspace.Model.Navigation.Exporter = new DocumentExport(host.StorageProvider);
        }

        try
        {
            await _workspace.Model.HomeAsync(default);
        }
        catch (Exception exception)
        {
            System.Diagnostics.Trace.TraceError(exception.GetType().Name);
        }
    }

    private void ModelChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (string.IsNullOrEmpty(args.PropertyName))
        {
            ArrangeDesk();
        }
    }

    private void Resized(object? sender, SizeChangedEventArgs args)
    {
        _workspace.Model.Resize(args.NewSize.Width, args.NewSize.Height);
        Resources["FormLimit"] = Math.Clamp(args.NewSize.Height - 114, 210, 620);
        ArrangeDesk();
    }

    private void ArrangeDesk()
    {
        var model = _workspace.Model;
        var columns = DeskGrid.ColumnDefinitions;
        if (columns[0].Width.IsAbsolute && columns[0].Width.Value > 0)
        {
            _left = columns[0].Width.Value;
        }

        if (columns[4].Width.IsAbsolute && columns[4].Width.Value > 0)
        {
            _right = columns[4].Width.Value;
        }

        LeftGrip.IsVisible = !model.Mobile && model.ShowQueue;
        RightGrip.IsVisible = !model.Narrow && model.ShowEditor;
        var stretch = new GridLength(1, GridUnitType.Star);
        columns[0].MinWidth = LeftGrip.IsVisible ? 304 : 0;
        columns[0].MaxWidth = LeftGrip.IsVisible ? 395 : double.PositiveInfinity;
        columns[0].Width = !model.ShowQueue ? new GridLength(0) : model.Mobile ? stretch : new GridLength(_left);
        columns[2].Width = model.ShowCard ? stretch : new GridLength(0);
        columns[2].MinWidth = model.ShowCard && !model.Mobile ? 375 : 0;
        columns[4].MinWidth = RightGrip.IsVisible ? 324 : 0;
        columns[4].MaxWidth = RightGrip.IsVisible ? 495 : double.PositiveInfinity;
        columns[4].Width = !model.ShowEditor ? new GridLength(0) : model.Narrow ? stretch : new GridLength(_right);
        PatientArea.Margin = model.Mobile ? new Thickness(10) : new Thickness(16, 18, 12, 16);
        EditorPanel.Margin = model.Narrow ? new Thickness(10) : new Thickness(2, 18, 17, 16);
    }

    private async void Release(object? sender, VisualTreeAttachmentEventArgs args)
    {
        DetachedFromVisualTree -= Release;
        _workspace.Model.PropertyChanged -= ModelChanged;
        SizeChanged -= Resized;
        try
        {
            await _workspace.DisposeAsync();
        }
        catch (Exception exception)
        {
            System.Diagnostics.Trace.TraceError(exception.GetType().Name);
        }
    }
}
