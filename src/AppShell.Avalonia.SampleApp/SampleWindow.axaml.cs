namespace AppShell.Avalonia.SampleApp;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;

public sealed partial class SampleWindow : Window
{
    private readonly SampleNavigationViewModel _viewModel;

    public SampleWindow()
        : this(new AppShellSession())
    {
    }

    public SampleWindow(AppShellSession session)
    {
        InitializeComponent();
        Shell.Session = session;
        _viewModel = new SampleNavigationViewModel(session.Navigation);
    }

    private async void OpenDocument(object? sender, RoutedEventArgs args)
    {
        await _viewModel.OpenDocumentAsync();
    }

    private async void OpenAppearance(object? sender, RoutedEventArgs args)
    {
        await _viewModel.OpenAppearanceAsync();
    }
}
