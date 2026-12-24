namespace AppShell.Avalonia.SampleApp.Views;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.SampleApp.Examples;
using global::AppShell.Avalonia.SampleApp.ViewModels.Delivery;
using global::AppShell.Avalonia.SampleApp.ViewModels.Documents;
using global::AppShell.Avalonia.SampleApp.ViewModels.Meetings;
using global::AppShell.Avalonia.SampleApp.ViewModels.Rename;

internal sealed partial class DocumentsPage : ContentPage
{
    private const string ToastText = "Document saved";
    private const string PositionedToastText = "Toast at (24, 96)";
    private const string ConfirmText = "Continue with this action?";
    private const string ConfirmedText = "Action confirmed";
    private const string PageRenameConfirmed = "Rename confirmed";
    private const string PageRenameCancelled = "Rename cancelled";
    private const string PageRenameNotOpened = "Rename page unavailable";
    private const string SampleMeetingTitle = "Project review";
    private const string SampleMeetingTime = "18 December, 14:00";

    private readonly AppShellSession _session;
    private readonly DocumentWorkflow _documents;
    private readonly DocumentFilterDemo _filters;
    private readonly DeliveryAddressDemo? _delivery;

    internal static PopupAnchorId RenameAnchor { get; } = new("rename");
    private static PopupAnchorId DeliveryAnchor { get; } = new("delivery-address");

    private static readonly ModalPresentation _adaptiveDelivery =
        new ModalPresentation.AnchoredAdaptive(new PopupAnchorId("adaptive-delivery"), 720,
            ModalPlacement.BottomSheet, FallbackOnAnchorLoss: true);

    internal DocumentsPage(AppShellSession session, DocumentWorkflow documents, DeliveryAddressDemo? delivery)
    {
        _session = session;
        _documents = documents;
        _delivery = delivery;
        _filters = new DocumentFilterDemo(session.BottomSheets);
        InitializeComponent();
        OpenDiEditorButton.IsVisible = session.PageScopeFactory is not null;
        OpenExistingDraftButton.IsVisible = session.PageScopeFactory is not null;
        DeliveryFormButtons.IsVisible = delivery is not null;
        MeetingExample.IsVisible = session.PageScopeFactory is not null;
        RefreshDocuments();
    }

    private void UpdateDocumentLayout(object? sender, SizeChangedEventArgs args)
    {
        // The content width already accounts for the current menu, padding and scroll bar.
        // Only this panel needs to observe it, including when a section is reattached.
        if (sender is StackPanel page && args.WidthChanged)
        {
            var width = args.NewSize.Width;
            page.Classes.Set("columns", width >= 720);
            page.Classes.Set("smallArt", width <= 839);
            page.Classes.Set("compactCover", width <= 619);
            page.Classes.Set("textOnly", width <= 319);
        }
    }

    private async void OpenDocument(object? sender, RoutedEventArgs args) =>
        await _documents.OpenAsync(DocumentName.Text!);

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
        var result = await _session.Modals.ShowAsync(AppShellOverlays.Meeting, draft, ModalPresentation.Dialog);
        if (result is OverlayResult<MeetingDraft>.Completed saved)
        {
            SavedMeetingStatus.Text = saved.Value.Title;
            SavedMeetingStatus.IsVisible = true;
        }
    }

    private async void EditFilters(object? sender, RoutedEventArgs args) => await FilterAsync(false);

    private async void EditResizableFilters(object? sender, RoutedEventArgs args) => await FilterAsync(true);

    private async Task FilterAsync(bool resizable)
    {
        await _filters.EditAsync(resizable);
        RefreshDocuments();
    }

    private void RefreshDocuments()
    {
        FilteredDocuments.ItemsSource = _filters.VisibleNames;
        EmptyResults.IsVisible = FilteredDocuments.ItemCount == 0;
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
            await ToastProgressDemo.RunAsync(_session.Toasts);
        }
        finally
        {
            button.IsEnabled = true;
        }
    }

    private void ShowToast(object? sender, RoutedEventArgs args) => _session.Toasts.Notify(ToastText);

    private async void ShowPositionedToast(object? sender, RoutedEventArgs args) =>
        await _session.Toasts.ShowAtAsync(new Point(24, 96), PositionedToastText);

    private async void ConfirmAction(object? sender, RoutedEventArgs args)
    {
        if (await _session.Dialogs.ConfirmAsync(ConfirmText))
        {
            _session.Toasts.Notify(ConfirmedText);
        }
    }

    private async void RenameOnPage(object? sender, RoutedEventArgs args)
    {
        var result = await _session.Navigation.PushForResultAsync<string, string>(DocumentName.Text!, context =>
            new ShellPageContent(new PageRenameView { DataContext = new PageRenameViewModel(context, _session.Dialogs) }));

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

    private async void RenameInDialog(object? sender, RoutedEventArgs args) =>
        ApplyRename(await _session.Dialogs.ShowAsync<string, string>(DocumentName.Text!, CreateRenameEditor));

    private async void RenameAdaptively(object? sender, RoutedEventArgs args) =>
        ApplyRename(await _session.Modals.ShowAsync<string, string>(DocumentName.Text!, CreateRenameEditor));

    private async void RenameInToast(object? sender, RoutedEventArgs args) =>
        ApplyRename(await _session.Toasts.ShowAsync<string, string>(DocumentName.Text!, CreateRenameEditor));

    internal Task PopupRenameOperation { get; private set; } = Task.CompletedTask;

    private async void RenameInPopup(object? sender, RoutedEventArgs args)
    {
        PopupRenameOperation = RenameInPopupAsync();
        await PopupRenameOperation;
    }

    private async Task RenameInPopupAsync() =>
        ApplyRename(
            await _session.Popups.ShowAsync<string, string>(RenameAnchor, DocumentName.Text!, CreateRenameEditor));

    private static RenameViewModel CreateRenameEditor(OverlayContext<string, string> context) => new(context);

    private void ApplyRename(OverlayResult<string> result)
    {
        if (result is OverlayResult<string>.Completed completed)
        {
            DocumentName.Text = completed.Value;
        }
    }
}
