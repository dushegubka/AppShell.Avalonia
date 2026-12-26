using Avalonia.Controls;
using AppShell.Avalonia.Navigation.Pages;
using AppShell.Avalonia.Navigation.Session;
using AppShell.Avalonia.Overlays.Hosting;
using AppShell.Avalonia.Overlays.Popups;
using AppShell.Avalonia.SampleApp.Composition;
using AppShell.Avalonia.SampleApp.ViewModels.Delivery;
using AppShell.Avalonia.SampleApp.ViewModels.Documents;
using AppShell.Avalonia.SampleApp.ViewModels.Travel;

namespace AppShell.Avalonia.SampleApp.Views;

public sealed partial class MainWindow : Window
{
    private readonly MainView _view;

    public MainWindow() : this(SampleComposition.CreateSession())
    {
    }

    internal MainWindow(ShellPageTransitions demoTransitions) : this(SampleComposition.CreateSession(), demoTransitions)
    {
    }

    private MainWindow(AppShellSession session, ShellPageTransitions? demoTransitions = null)
        : this(session, new DocumentWorkflow(session.Navigation, session.Dialogs), demoTransitions)
    {
    }

    internal MainWindow(AppShellSession session, DocumentWorkflow documents,
        ShellPageTransitions? demoTransitions = null,
        TravelWorkflow? travel = null, DeliveryAddressDemo? delivery = null)
    {
        InitializeComponent();
        _view = new MainView(session, documents, demoTransitions, travel, delivery);
        Content = _view;
    }

    internal MainView Workspace => _view;

    internal static PopupAnchorId RenameAnchor => DocumentsPage.RenameAnchor;
    internal AppShellSession Session => _view.Session;
    internal NavigationEventsPanel EventsPanel => _view.EventsPanel;
    internal void ShowNavigationEvents(bool show = true) => _view.EventToggle.IsChecked = show;
    internal global::AppShell.Avalonia.Controls.AppShell ShellControl => _view.ShellControl;
    internal AppShellOverlayHost OverlayHost => _view.OverlayHost;
    internal Task PopupRenameOperation => _view.PopupRenameOperation;
    internal string? TicketScanStatus => _view.LastTicketScanStatus;
}
