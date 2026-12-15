namespace AppShell.Avalonia.Atlas.Views;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Atlas.ViewModels;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(AppShellSession session, WorkspaceViewModel workspace) : this()
    {
        Shell.Session = session;
        Layers.Session = session;
        DataContext = workspace;
    }
}
