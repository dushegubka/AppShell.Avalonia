using Avalonia.Controls;
using AppShell.Avalonia.Navigation;
using AppShell.Avalonia.Overlays;
using AppShell.Avalonia.SampleApp.Composition;

namespace AppShell.Avalonia.SampleApp.Views;

using global::AppShell.Avalonia.SampleApp.ViewModels.Delivery;
using global::AppShell.Avalonia.SampleApp.ViewModels.Documents;
using global::AppShell.Avalonia.SampleApp.ViewModels.Travel;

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

    internal static PopupAnchorId RenameAnchor => MainView.RenameAnchor;
    internal AppShellSession Session => _view.Session;
    internal global::AppShell.Avalonia.Controls.AppShell ShellControl => _view.ShellControl;
    internal AppShellOverlayHost OverlayHost => _view.OverlayHost;
    internal Task PopupRenameOperation => _view.PopupRenameOperation;
    internal string? TicketScanStatus => _view.LastTicketScanStatus;
}
