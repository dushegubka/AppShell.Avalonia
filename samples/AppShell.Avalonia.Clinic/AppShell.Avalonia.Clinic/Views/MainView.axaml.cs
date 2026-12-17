namespace AppShell.Avalonia.Clinic.Views;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Clinic.Presentation;
using global::AppShell.Avalonia.Clinic.Composition;

public sealed partial class MainView : UserControl
{
    private readonly Workspace _workspace;

    public MainView() : this(Workspace.Create())
    {
    }

    public MainView(Workspace workspace)
    {
        _workspace = workspace;
        InitializeComponent();
        Shell.Session = workspace.Model.Navigation.Session;
        Layers.Session = workspace.Model.Navigation.Session;
        workspace.Model.Navigation.Configure(workspace.Model);
        DataContext = workspace.Model;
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

    private void Resized(object? sender, SizeChangedEventArgs args)
    {
        _workspace.Model.Resize(args.NewSize.Width, args.NewSize.Height);
        Resources["FormLimit"] = Math.Clamp(args.NewSize.Height - 114, 210, 620);
    }

    private async void Release(object? sender, VisualTreeAttachmentEventArgs args)
    {
        DetachedFromVisualTree -= Release;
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
