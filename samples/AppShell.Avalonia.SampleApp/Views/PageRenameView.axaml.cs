using Avalonia.Controls;
using Avalonia.Interactivity;
using AppShell.Avalonia.SampleApp.ViewModels.Rename;

namespace AppShell.Avalonia.SampleApp.Views;

public sealed partial class PageRenameView : ContentPage
{
    public PageRenameView()
    {
        InitializeComponent();
    }

    private async void ConfirmRename(object? sender, RoutedEventArgs args)
    {
        if (DataContext is PageRenameViewModel editor)
        {
            await editor.ConfirmAsync();
        }
    }
}
