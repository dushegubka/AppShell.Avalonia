using Avalonia.Controls;
using AppShell.Avalonia.Navigation;
using AppShell.Avalonia.Overlays;
using AppShell.Avalonia.SampleApp.Composition;
using AppShell.Avalonia.SampleApp.ViewModels;

namespace AppShell.Avalonia.SampleApp.Views;

public sealed partial class MainWindow : Window
{
    private readonly MainView _view;

    public MainWindow() : this(SampleComposition.CreateSession())
    {
    }

    private MainWindow(AppShellSession session)
        : this(session, new DocumentWorkflow(session.Navigation, session.Dialogs))
    {
    }

    internal MainWindow(AppShellSession session, DocumentWorkflow documents)
    {
        InitializeComponent();
        _view = new MainView(session, documents);
        Content = _view;
    }

    internal static PopupAnchorId RenameAnchor => MainView.RenameAnchor;
    internal AppShellSession Session => _view.Session;
    internal global::AppShell.Avalonia.Controls.AppShell ShellControl => _view.ShellControl;
    internal AppShellOverlayHost OverlayHost => _view.OverlayHost;
    internal Task PopupRenameOperation => _view.PopupRenameOperation;
}
