namespace AppShell.Avalonia.SampleApp;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;

public sealed partial class SampleWindow : Window
{
    private const string DocumentTitle = "Project notes";
    private const string DocumentBody = "Switch to Settings and back to keep this document open.";
    private const string AppearanceTitle = "Appearance";
    private const string AppearanceBody = "Resize the window to move the navigation between the bottom and the left edge.";

    public SampleWindow()
    {
        InitializeComponent();
    }

    private async void OpenDocument(object? sender, RoutedEventArgs args)
    {
        await Documents.PushAsync(CreateDetails(DocumentTitle, DocumentBody));
    }

    private async void OpenAppearance(object? sender, RoutedEventArgs args)
    {
        await Settings.PushAsync(CreateDetails(AppearanceTitle, AppearanceBody));
    }

    private static ContentPage CreateDetails(string title, string body) => new()
    {
        Header = title,
        Content = new TextBlock { Text = body, Margin = new Thickness(24), TextWrapping = global::Avalonia.Media.TextWrapping.Wrap }
    };
}
