namespace AppShell.Avalonia.Patchbay.Presentation;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::AppShell.Avalonia.Patchbay.ViewModels.Forms;
using global::AppShell.Avalonia.Patchbay.ViewModels.Planning;
using global::AppShell.Avalonia.Patchbay.ViewModels.Racks;
using global::AppShell.Avalonia.Patchbay.ViewModels.Tools;
using global::AppShell.Avalonia.Patchbay.Views.Forms;
using global::AppShell.Avalonia.Patchbay.Views.Racks;
using global::AppShell.Avalonia.Patchbay.Views.Tools;

public sealed class DeskNavigation
{
    private static readonly ModalPresentation _adaptive =
        new ModalPresentation.Adaptive(680, ModalPlacement.BottomSheet, ModalPlacement.Dialog);

    private readonly AppShellSession _session;
    private OverlayContext<SidePanelViewModel, bool>? _tool;

    public DeskNavigation(AppShellSession session)
    {
        _session = session;
    }

    public Task BackAsync(CancellationToken token) => _session.Navigation.GoBackAsync(token);

    public Task NotifyAsync(string text, CancellationToken token) =>
        _session.Toasts.ShowAsync(text, cancellationToken: token);

    public Task ShowMapAsync(RackPaneViewModel pane, CancellationToken token) =>
        OpenAsync(pane.Region, new BuildingView { DataContext = pane }, true, token);

    public Task ShowModuleAsync(RackPaneViewModel pane, ModuleViewModel module, CancellationToken token) =>
        OpenAsync(pane.Region, new ModuleView { DataContext = module }, true, token);

    public Task ShowPortAsync(RackPaneViewModel pane, PortViewModel port, CancellationToken token) =>
        OpenAsync(pane.Region, new PortView { DataContext = port }, false, token);

    private static Task OpenAsync(NavigationRegion region, UserControl content, bool replace, CancellationToken token)
    {
        var page = new ContentPage { Content = content };
        NavigationPage.SetHasNavigationBar(page, false);
        var request = new ShellPageRequest(page);
        return replace ? region.ReplaceStackAsync(request, token) : region.PushAsync(request, token);
    }

    public async Task<Rack?> SearchAsync(Rack current, CancellationToken token)
    {
        var response = await _session.Modals.ShowAsync<Rack, Rack>(current,
            static context => new RackSearch { DataContext = new RackSearchViewModel(context) }, _adaptive, token);
        return response is OverlayResult<Rack>.Completed chosen ? chosen.Value : null;
    }

    public async Task<int?> ReviewAsync(BoardViewModel board, CancellationToken token)
    {
        var response = await _session.Modals.ShowAsync<BoardViewModel, int>(board,
            static context => new Review { DataContext = new ReviewViewModel(context) }, _adaptive, token);
        return response is OverlayResult<int>.Completed review ? review.Value : null;
    }

    public async Task ShowToolAsync(SidePanelViewModel model, CancellationToken token)
    {
        if (_tool is not null)
        {
            return;
        }

        try
        {
            await _session.Modals.ShowAsync<SidePanelViewModel, bool>(model, context =>
            {
                _tool = context;
                return new ToolPanel { DataContext = context.Input };
            }, _adaptive, token);
        }
        finally
        {
            _tool = null;
        }
    }

    public void DismissTool() => _tool?.Complete(true);
}
