namespace AppShell.Avalonia.Orbita.Presentation;

using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Orbita.Journal;
using global::AppShell.Avalonia.Orbita.ViewModels;
using global::AppShell.Avalonia.Orbita.ViewModels.Journal;
using global::AppShell.Avalonia.Orbita.Views;
using global::AppShell.Avalonia.Orbita.Views.Journal;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class WorkspaceNavigation
{
    public const string PanelAnchor = "array-reading";
    public const string FleetSection = "fleet";
    public const string JournalSection = "journal";
    private readonly AppShellSession _session;

    public WorkspaceNavigation(AppShellSession session)
    {
        _session = session;
    }

    public Task BackAsync(CancellationToken token) => _session.Navigation.GoBackAsync(token);

    public async Task HomeAsync(CancellationToken token)
    {
        var section = new ShellSectionId(FleetSection);
        if (await _session.Navigation.SelectSectionAsync(section, token) == NavigationResult.Completed)
        {
            await _session.Navigation.ResetSectionAsync(section, token);
        }
    }

    public Task JournalAsync(CancellationToken token) =>
        _session.Navigation.SelectSectionAsync(new ShellSectionId(JournalSection), token);

    public Task AnalyzeAsync(MainViewModel model, CancellationToken token) =>
        OpenAsync(new AnalysisPage { DataContext = model }, token);

    public Task<NavigationResult> InspectAsync(MainViewModel model, CancellationToken token) =>
        OpenAsync(new PanelPage { DataContext = model }, token);

    private Task<NavigationResult> OpenAsync(UserControl view, CancellationToken token)
    {
        var page = new ContentPage { Content = view };
        NavigationPage.SetHasNavigationBar(page, false);
        return _session.Navigation.PushAsync(new ShellPageRequest(page), token);
    }

    public async Task<Observation?> EditAsync(MainViewModel model, CancellationToken token)
    {
        if (_session.Navigation.Current.CurrentContent is not PanelPage)
        {
            if (await InspectAsync(model, token) != NavigationResult.Completed)
            {
                return null;
            }

            // The anchor belongs to the new page. Wait for its first layout before requesting the popup.
            await Dispatcher.UIThread.InvokeAsync(static () => { }, DispatcherPriority.Loaded);
        }

        var presentation = new ModalPresentation.AnchoredAdaptive(new PopupAnchorId(PanelAnchor), 800,
            ModalPlacement.BottomSheet, FallbackOnAnchorLoss: true);
        var result = await _session.Modals.ShowAsync<PanelReading, Observation>(model.Reading,
            static context => new ReportForm { DataContext = new ReportViewModel(context) }, presentation, token);
        return result is OverlayResult<Observation>.Completed success ? success.Value : null;
    }

    public async Task<bool> RequestUndoAsync(EntryViewModel entry, CancellationToken token)
    {
        var result = await _session.Toasts.ShowAsync<EntryViewModel, bool>(entry,
            static context => new TransferToast { DataContext = new TransferViewModel(context) },
            TimeSpan.FromSeconds(10), token);
        return result is OverlayResult<bool>.Completed { Value: true };
    }
}
