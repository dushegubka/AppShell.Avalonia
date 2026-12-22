using Avalonia.Controls;
using Avalonia.Interactivity;
using AppShell.Avalonia.Dispatch.ViewModels.Desk;

namespace AppShell.Avalonia.Dispatch.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
        SizeChanged += OnSizeChanged;
    }

    public MainView(DeskViewModel model) : this()
    {
        DataContext = model;
    }

    private void FocusSearch(object? sender, RoutedEventArgs args)
    {
        SearchInput.Focus();
        SearchInput.SelectAll();
    }

    private void OnSizeChanged(object? sender, SizeChangedEventArgs args)
    {
        Classes.Set("compact", args.NewSize.Width < 680);
        Classes.Set("medium", args.NewSize.Width < 1060);
    }
}
