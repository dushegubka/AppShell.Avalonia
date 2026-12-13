using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Microsoft.Extensions.DependencyInjection;
using AppShell.Avalonia.Navigation.Pages;
using AppShell.Avalonia.Navigation.Results;
using AppShell.Avalonia.Navigation.Session;
using AppShell.Avalonia.Overlays.Modals;
using AppShell.Avalonia.Overlays.Popups;
using AppShell.Avalonia.Overlays.Results;
using AppShell.Avalonia.Overlays.Toasts;
using AppShell.Avalonia.Overlays.Toasts.Stack;
using AppShell.Avalonia.SampleApp.Composition;
using AppShell.Avalonia.SampleApp.Examples;
using AppShell.Avalonia.SampleApp.ViewModels.Delivery;
using AppShell.Avalonia.SampleApp.ViewModels.Documents;
using AppShell.Avalonia.SampleApp.ViewModels.Meetings;
using AppShell.Avalonia.SampleApp.ViewModels.Rename;
using AppShell.Avalonia.SampleApp.ViewModels.Travel;
using Button = Avalonia.Controls.Button;

namespace AppShell.Avalonia.SampleApp.Views;

public sealed partial class MainView : UserControl
{
    private const string ToastText = "Document saved";
    private const string PositionedToastText = "Toast at (24, 96)";
    private const string ConfirmText = "Continue with this action?";
    private const string ConfirmedText = "Action confirmed";
    private const string AlternateThemeKey = "AlternateShellTheme";
    private const string PageRenameConfirmed = "Rename confirmed";
    private const string PageRenameCancelled = "Rename cancelled";
    private const string PageRenameNotOpened = "Rename page unavailable";
    private const string SampleMeetingTitle = "Project review";
    private const string SampleMeetingTime = "18 December, 14:00";
    private const string TicketAccepted = "Accepted ticket: {0}";
    private const string TicketScanClosed = "Scan closed without a ticket";
    private const string TicketScannerUnavailable = "Ticket scanner unavailable";

    private const string ToastPolicyWaiting =
        "The ordinary toast uses the {0:g}-second session timeout. Finish the check to show the review toast.";

    private const string ToastPolicyFinished =
        "Ordinary toast: {0:g} seconds (session). Review toast: {1:g} seconds (policy). The muted notice was discarded.";

    private const string ToastPolicyInterrupted = "The background check ended before a decision was applied.";

    private static readonly IToastStackPolicy _newestInputFirst = ToastStackPolicies.Create(
        static toasts => toasts.OrderByDescending(static toast => toast.IsInteractive)
            .ThenByDescending(static toast => toast.ArrivalOrder),
        static (incoming, visible) => incoming.IsInteractive && !visible.IsInteractive);

    private readonly DocumentWorkflow _documents;
    private readonly DocumentFilterDemo _filters;
    private readonly DeliveryAddressDemo? _delivery;
    private readonly TravelWorkflow? _travel;
    private ToastPolicyDemo? _toastPolicyDemo;

    internal static PopupAnchorId RenameAnchor { get; } = new("rename");
    internal static PopupAnchorId DeliveryAnchor { get; } = new("delivery-address");

    private static readonly ModalPresentation _adaptiveDelivery =
        new ModalPresentation.AnchoredAdaptive(new PopupAnchorId("adaptive-delivery"), 720,
            ModalPlacement.BottomSheet, FallbackOnAnchorLoss: true);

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
        var navigationDemo = new NavigationDemo(session.StackNavigation, demoTransitions);
        _travel = travel;
        if (travel is null)
        {
            Shell.Items.Remove(TravelSection);
        }

        NavigationDemoSection.Header = NavigationDemo.Title;
        NavigationDemoSection.RootPageRequest = new ShellPageRequest(navigationDemo.CreateRootAsync);
        Shell.Session = session;
        Layers.Session = session;
        OpenDiEditorButton.IsVisible = documents.CanOpenMappedEditor;
        OpenExistingDraftButton.IsVisible = documents.CanOpenMappedEditor;
        _documents = documents;
        _filters = new DocumentFilterDemo(session.BottomSheets);
        _delivery = delivery;
        DeliveryFormButtons.IsVisible = delivery is not null;
        NewMeetingButton.IsVisible = session.PageScopeFactory is not null;
        FilteredDocuments.ItemsSource = _filters.VisibleNames;
        TabPlacementChoice.SelectedIndex = 0;
        ToastCornerChoice.SelectedIndex = 0;
    }

    internal AppShellSession Session { get; }

    private void ToggleNavigationEvents(object? sender, RoutedEventArgs args) =>
        EventsPanel.Display(EventToggle.IsChecked == true ? Session.NavigationEvents : null);

    internal string? LastTicketScanStatus => TicketScanStatus.Text;
    internal global::AppShell.Avalonia.Controls.AppShell ShellControl => Shell;
    internal global::AppShell.Avalonia.Overlays.Hosting.AppShellOverlayHost OverlayHost => Layers;

    private void SwitchLayout(object? sender, RoutedEventArgs args)
    {
        Shell.Theme = AlternateLayout.IsChecked == true ? (ControlTheme)Resources[AlternateThemeKey]! : null;
    }

    private async void TrackFlight(object? sender, RoutedEventArgs args)
    {
        if (_travel is { } travel)
        {
            await travel.TrackFlightAsync();
        }
    }

    private static readonly Uri _deliveryLink = new("shop://delivery/42%20Market%20Street");
    private static readonly Uri _flightLink = new("travel://flights/501");

    private async void OpenFlightLink(object? sender, RoutedEventArgs args)
    {
        if (_travel is { } travel)
        {
            await travel.OpenLinkAsync(_flightLink);
        }
    }

    private async void ScanLinkedTicket(object? sender, RoutedEventArgs args)
    {
        if (_travel is { } travel)
        {
            var uri = travel.Links.CreateUri(AppShellPages.TicketScanner, TicketFormat.Aztec);
            var result = await travel.Links.OpenForResultAsync<TicketCode>(uri);
            ShowScanResult(result.Page);
        }
    }

    private async void OpenDeliveryLink(object? sender, RoutedEventArgs args)
    {
        if (_travel is { } travel)
        {
            var links = travel.Links.Present(AppShellOverlays.DeliveryAddress, ModalPresentation.BottomSheet);
            var result = await links.OpenForResultAsync<string>(_deliveryLink);
            if (result.Form is OverlayResult<string>.Completed saved)
            {
                LinkedAddress.Text = saved.Value;
            }
        }
    }

    private async void ScanTicket(object? sender, RoutedEventArgs args)
    {
        if (_travel is not { } travel)
        {
            return;
        }

        ShowScanResult(await travel.ScanTicketAsync());
    }

    private void ShowScanResult(ShellPageResult<TicketCode>? result)
    {
        TicketScanStatus.Text = result switch
        {
            ShellPageResult<TicketCode>.Completed accepted =>
                string.Format(CultureInfo.CurrentCulture, TicketAccepted, accepted.Value.Value),
            ShellPageResult<TicketCode>.Closed => TicketScanClosed,
            _ => TicketScannerUnavailable
        };
    }

    private async void OpenDocument(object? sender, RoutedEventArgs args) =>
        await _documents.OpenAsync();

    private async void OpenDiEditor(object? sender, RoutedEventArgs args) =>
        await _documents.OpenNewEditorAsync();

    private async void OpenExistingDraft(object? sender, RoutedEventArgs args) =>
        await _documents.OpenDraftAsync();

    private async void EditDeliveryInDialog(object? sender, RoutedEventArgs args) =>
        await ShowDeliveryResultAsync(_delivery?.EditAsync(ModalPresentation.Dialog));

    private async void EditDeliveryInSheet(object? sender, RoutedEventArgs args) =>
        await ShowDeliveryResultAsync(_delivery?.EditAsync(ModalPresentation.BottomSheet));

    private async void EditDeliveryInPopup(object? sender, RoutedEventArgs args) =>
        await ShowDeliveryResultAsync(_delivery?.EditInPopupAsync(DeliveryAnchor));

    private async void EditDeliveryInToast(object? sender, RoutedEventArgs args) =>
        await ShowDeliveryResultAsync(_delivery?.EditInToastAsync());

    private async void EditDeliveryAdaptively(object? sender, RoutedEventArgs args) =>
        await ShowDeliveryResultAsync(_delivery?.EditAsync(_adaptiveDelivery));

    private async Task ShowDeliveryResultAsync(Task<OverlayResult<string>>? pending)
    {
        if (pending is not null && await pending is OverlayResult<string>.Completed saved)
        {
            DeliveryAddressStatus.Text = saved.Value;
            DeliveryAddressStatus.IsVisible = true;
        }
    }

    private async void OpenMeeting(object? sender, RoutedEventArgs args)
    {
        var draft = new MeetingDraft(SampleMeetingTitle, SampleMeetingTime, []);
        var result = await Session.Modals.ShowAsync(AppShellOverlays.Meeting, draft, ModalPresentation.Dialog);
        if (result is OverlayResult<MeetingDraft>.Completed saved)
        {
            SavedMeetingStatus.Text = saved.Value.Title;
            SavedMeetingStatus.IsVisible = true;
        }
    }

    private async void EditFilters(object? sender, RoutedEventArgs args)
    {
        await _filters.EditAsync();
        FilteredDocuments.ItemsSource = _filters.VisibleNames;
    }

    private async void EditResizableFilters(object? sender, RoutedEventArgs args)
    {
        await _filters.EditAsync(resizable: true);
        FilteredDocuments.ItemsSource = _filters.VisibleNames;
    }

    private async void ShowProgressToast(object? sender, RoutedEventArgs args)
    {
        if (sender is not Button button)
        {
            return;
        }

        button.IsEnabled = false;
        try
        {
            await ToastProgressDemo.RunAsync(Session.Toasts);
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    private async void BackFromFilters(object? sender, RoutedEventArgs args) =>
        await Session.Navigation.GoBackAsync();

    private void ApplyFilters(object? sender, RoutedEventArgs args)
    {
        if (sender is Button { DataContext: DocumentFilterEditor editor })
        {
            editor.Apply();
        }
    }

    private void ChangeTabPlacement(object? sender, SelectionChangedEventArgs args)
    {
        if (sender is ComboBox { SelectedItem: ComboBoxItem { Tag: Dock placement } })
        {
            Shell.TabStripPlacement = placement;
        }
        else
        {
            Shell.ClearValue(TabControl.TabStripPlacementProperty);
        }
    }

    private void ChangeToastCorner(object? sender, SelectionChangedEventArgs args)
    {
        if (sender is ComboBox { SelectedItem: ComboBoxItem { Tag: ToastCorner corner } })
        {
            Layers.ToastCorner = corner;
        }
    }

    private void ChangeToastStackPosition(object? sender, RoutedEventArgs args)
    {
        Layers.ToastStackPosition = sender is global::Avalonia.Controls.CheckBox { IsChecked: true }
            ? new Point(250, 100)
            : null;
    }

    private void ChangeToastLimit(object? sender, RoutedEventArgs args) =>
        Layers.MaxVisibleToasts = sender is global::Avalonia.Controls.CheckBox { IsChecked: true } ? 2 : null;

    private void ChangeInteractiveToastLimit(object? sender, RoutedEventArgs args) =>
        Layers.MaxVisibleInteractiveToasts =
            sender is global::Avalonia.Controls.CheckBox { IsChecked: true } ? 1 : null;

    private void ChangeToastStackPolicy(object? sender, RoutedEventArgs args) =>
        Layers.ToastStackPolicy = sender is global::Avalonia.Controls.CheckBox { IsChecked: true }
            ? _newestInputFirst
            : ToastStackPolicies.InteractiveFirst;

    private async void ShowToast(object? sender, RoutedEventArgs args) => await Session.Toasts.Show(ToastText);

    private async void RunToastPolicyDemo(object? sender, RoutedEventArgs args)
    {
        var demo = new ToastPolicyDemo(Session.Toasts);
        var previousPolicy = Layers.ToastStackPolicy;
        _toastPolicyDemo = demo;
        StartToastPolicyDemo.IsEnabled = false;
        ReleaseToastPolicyDemo.IsEnabled = true;
        var sessionSeconds = Session.DefaultToastDuration.TotalSeconds;
        ToastPolicyStatus.Text = string.Format(CultureInfo.CurrentCulture, ToastPolicyWaiting, sessionSeconds);
        Layers.ToastStackPolicy = demo.Policy;

        try
        {
            var (muted, important) = demo.Run();
            var result = await muted;
            ToastPolicyStatus.Text = result == OverlayDismissal.DismissedByPolicy
                ? string.Format(CultureInfo.CurrentCulture, ToastPolicyFinished, sessionSeconds,
                    ToastPolicyDemo.ReviewDuration.TotalSeconds)
                : ToastPolicyInterrupted;
            await important;
        }
        finally
        {
            if (ReferenceEquals(Layers.ToastStackPolicy, demo.Policy))
            {
                Layers.ToastStackPolicy = previousPolicy;
            }

            _toastPolicyDemo = null;
            StartToastPolicyDemo.IsEnabled = true;
            ReleaseToastPolicyDemo.IsEnabled = false;
        }
    }

    private void FinishToastPolicyDemo(object? sender, RoutedEventArgs args)
    {
        ReleaseToastPolicyDemo.IsEnabled = false;
        _toastPolicyDemo?.Finish();
    }

    private async void ShowPositionedToast(object? sender, RoutedEventArgs args) =>
        await Session.Toasts.ShowAt(PositionedToastText, new Point(24, 96));

    private async void ConfirmAction(object? sender, RoutedEventArgs args)
    {
        if (await Session.Dialogs.ConfirmAsync(ConfirmText))
        {
            await Session.Toasts.Show(ConfirmedText);
        }
    }

    private async void RenameOnPage(object? sender, RoutedEventArgs args)
    {
        var result = await Session.PageResults.PushForResultAsync<string, string>(DocumentName.Text!, context =>
            new ShellPageContent(new PageRenameView { DataContext = new PageRenameEditor(context, Session.Dialogs) }));

        if (result is ShellPageResult<string>.Completed completed)
        {
            DocumentName.Text = completed.Value;
            PageRenameStatus.Text = PageRenameConfirmed;
        }
        else
        {
            PageRenameStatus.Text =
                result is ShellPageResult<string>.Closed ? PageRenameCancelled : PageRenameNotOpened;
        }

        PageRenameStatus.IsVisible = true;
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

    private async void RenameInDialog(object? sender, RoutedEventArgs args) =>
        ApplyRename(await Session.Dialogs.ShowAsync<string, string>(DocumentName.Text!, CreateRenameEditor));

    private async void RenameAdaptively(object? sender, RoutedEventArgs args) =>
        ApplyRename(await Session.Modals.ShowAsync<string, string>(DocumentName.Text!, CreateRenameEditor,
            new ModalPresentation.Adaptive(700, ModalPlacement.BottomSheet, ModalPlacement.Dialog)));

    private async void RenameInToast(object? sender, RoutedEventArgs args) =>
        ApplyRename(await Session.Toasts.ShowAsync<string, string>(DocumentName.Text!, CreateRenameEditor));

    internal Task PopupRenameOperation { get; private set; } = Task.CompletedTask;

    private async void RenameInPopup(object? sender, RoutedEventArgs args)
    {
        PopupRenameOperation = RenameInPopupAsync();
        await PopupRenameOperation;
    }

    private async Task RenameInPopupAsync() =>
        ApplyRename(
            await Session.Popups.ShowAsync<string, string>(RenameAnchor, DocumentName.Text!, CreateRenameEditor));

    private static RenameEditor CreateRenameEditor(OverlayContext<string, string> context) => new(context);

    private void ApplyRename(OverlayResult<string> result)
    {
        if (result is OverlayResult<string>.Completed completed)
        {
            DocumentName.Text = completed.Value;
        }
    }
}
