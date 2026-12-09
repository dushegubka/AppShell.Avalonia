namespace AppShell.Avalonia.SampleApp;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::Avalonia.Styling;

public sealed partial class SampleWindow : Window
{
    private const string RenameAnchor = "rename";
    private const string CustomThemeKey = "SampleShellTheme";
    private const string ProgressMessage = "Export progress: {0}%";
    private static readonly ToastKey _progressToast = new("export-progress");
    private readonly SampleNavigationViewModel _viewModel;
    private readonly AppShellSession _session;
    private int _progress;

    public SampleWindow()
        : this(new AppShellSession())
    {
    }

    public SampleWindow(AppShellSession session)
        : this(session, new SampleNavigationViewModel(session.Navigation))
    {
    }

    internal SampleWindow(AppShellSession session, SampleNavigationViewModel viewModel)
    {
        InitializeComponent();
        Layers.Session = session;
        Shell.Session = session;
        _session = session;
        _viewModel = viewModel;
    }

    private async void OpenDocument(object? sender, RoutedEventArgs args)
    {
        await _viewModel.OpenDocumentAsync();
    }

    private async void OpenAppearance(object? sender, RoutedEventArgs args)
    {
        await _viewModel.OpenAppearanceAsync();
    }

    private async void RenameInDialog(object? sender, RoutedEventArgs args) =>
        ApplyRename(await _session.Dialogs.ShowAsync<string, string>(RenameResult.Text!, static context => new RenameEditor(context)));

    private async void RenameInToast(object? sender, RoutedEventArgs args) =>
        ApplyRename(await _session.Toasts.ShowAsync<string, string>(RenameResult.Text!, static context => new RenameEditor(context)));

    private async void RenameInPopup(object? sender, RoutedEventArgs args) =>
        ApplyRename(await _session.Popups.ShowAsync<string, string>(new PopupAnchorId(RenameAnchor),
            RenameResult.Text!, static context => new RenameEditor(context)));

    private async void UpdateProgressToast(object? sender, RoutedEventArgs args)
    {
        _progress = _progress == 100 ? 25 : _progress + 25;
        await _session.Toasts.Show(_progressToast,
            string.Format(System.Globalization.CultureInfo.CurrentCulture, ProgressMessage, _progress));
    }

    private void ApplyRename(OverlayResult<string> result)
    {
        if (result is OverlayResult<string>.Completed completed)
        {
            RenameResult.Text = completed.Value;
        }
    }

    internal void UseCustomShellTheme(bool enabled)
    {
        Shell.Theme = enabled ? (ControlTheme)Resources[CustomThemeKey]! : null;
    }

    private void SwitchShellTheme(object? sender, RoutedEventArgs args) => UseCustomShellTheme(Shell.Theme is null);
}
