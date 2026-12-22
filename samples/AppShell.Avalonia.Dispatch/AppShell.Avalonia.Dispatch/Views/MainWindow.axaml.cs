using Avalonia.Controls;
using AppShell.Avalonia.Dispatch.ViewModels.Desk;

namespace AppShell.Avalonia.Dispatch.Views;

public partial class MainWindow : Window
{
    private const string ReviewTitle = "Dispatch · Согласование изменений";

    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(MainView view) : this()
    {
        Content = view;
        DataContext = view.DataContext;
    }

    internal Task OpenRequestsAsync(CancellationToken token)
    {
        Title = ReviewTitle;
        token.ThrowIfCancellationRequested();
        return ((DeskViewModel)DataContext!).ReviewCommand.ExecuteAsync(null);
    }
}
