namespace AppShell.Avalonia.Patchbay.Views;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Patchbay.Composition;

public sealed partial class MainWindow : Window
{
    public MainWindow() : this(Workspace.Create())
    {
    }

    public MainWindow(Workspace workspace)
    {
        InitializeComponent();
        Content = new MainView(workspace);
    }
}
