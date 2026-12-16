namespace AppShell.Avalonia.Orbita.Views;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Orbita.ViewModels;

public sealed partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
    }

    public MainView(AppShellSession session, MainViewModel workspace) : this()
    {
        Layers.Session = session;
        Shell.Session = session;
        DataContext = workspace;
    }
}
