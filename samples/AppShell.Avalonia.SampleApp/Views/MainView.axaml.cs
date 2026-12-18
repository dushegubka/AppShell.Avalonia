namespace AppShell.Avalonia.SampleApp.Views;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.SampleApp.Composition;
using global::AppShell.Avalonia.SampleApp.Examples;
using global::AppShell.Avalonia.SampleApp.ViewModels.Delivery;
using global::AppShell.Avalonia.SampleApp.ViewModels.Documents;
using global::AppShell.Avalonia.SampleApp.ViewModels.Rename;
using global::AppShell.Avalonia.SampleApp.ViewModels.Travel;
using ShellControl = global::AppShell.Avalonia.Controls.AppShell;

public sealed partial class MainView : UserControl
{
    private readonly DocumentsPage _documents;
    private readonly TravelPage? _travel;

    public MainView() : this(SampleComposition.CreateSession())
    {
    }

    internal MainView(AppShellSession session)
        : this(session, new DocumentWorkflow(session.Navigation, session.Dialogs))
    {
    }

    internal MainView(AppShellSession session, DocumentWorkflow documents, ShellPageTransitions? demoTransitions = null,
        TravelWorkflow? travel = null, DeliveryAddressDemo? delivery = null)
    {
        InitializeComponent();
        Session = session;
        var navigationDemo = new NavigationDemo(session.Navigation, demoTransitions);
        _documents = new DocumentsPage(session, documents, delivery);
        DocumentsSection.Content = _documents;
        SettingsSection.Content = new SettingsPage(Shell, Layers);
        NotificationsSection.Content = new NotificationsPage(session, Layers);
        if (travel is null)
        {
            Shell.Items.Remove(TravelSection);
        }
        else
        {
            _travel = new TravelPage(travel);
            TravelSection.Content = _travel;
        }

        NavigationDemoSection.Header = NavigationDemo.Title;
        NavigationDemoSection.RootPageRequest = new ShellPageRequest(navigationDemo.CreateRootAsync);
        Shell.Session = session;
        Layers.Session = session;
    }

    internal AppShellSession Session { get; }
    internal ShellControl ShellControl => Shell;
    internal AppShellOverlayHost OverlayHost => Layers;
    internal string? LastTicketScanStatus => _travel?.ScanStatus;
    internal Task PopupRenameOperation => _documents.PopupRenameOperation;

    private void ToggleNavigationEvents(object? sender, RoutedEventArgs args) =>
        EventsPanel.Display(EventToggle.IsChecked == true ? Session.NavigationEvents : null);

    private async void BackFromFilters(object? sender, RoutedEventArgs args) =>
        await Session.Navigation.GoBackAsync();

    private void ApplyFilters(object? sender, RoutedEventArgs args)
    {
        if (sender is Button { DataContext: DocumentFilterEditor editor })
        {
            editor.Apply();
        }
    }

    private void KeepEditingRename(object? sender, RoutedEventArgs args)
    {
        if (sender is Button { DataContext: DiscardRenamePrompt prompt })
        {
            prompt.KeepEditing();
        }
    }

    private void DiscardRename(object? sender, RoutedEventArgs args)
    {
        if (sender is Button { DataContext: DiscardRenamePrompt prompt })
        {
            prompt.Discard();
        }
    }
}
