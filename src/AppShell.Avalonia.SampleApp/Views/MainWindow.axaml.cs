using Avalonia.Controls;
using Avalonia.Interactivity;
using AppShell.Avalonia.Navigation;
using AppShell.Avalonia.Overlays;
using AppShell.Avalonia.SampleApp.ViewModels;

namespace AppShell.Avalonia.SampleApp.Views;

public sealed partial class MainWindow : Window
{
    private const string DocumentTitle = "Project notes";
    private const string DocumentBody = "Resize the window and switch sections. This document stays open.";
    private const string ToastText = "Document saved";
    private const string ConfirmText = "Continue with this action?";
    private const string ConfirmedText = "Action confirmed";
    internal static PopupAnchorId RenameAnchor { get; } = new("rename");

    public MainWindow() : this(new AppShellSession())
    {
    }

    internal MainWindow(AppShellSession session)
    {
        InitializeComponent();
        Session = session;
        Shell.Session = session;
        Layers.Session = session;
    }

    internal AppShellSession Session { get; }
    internal global::AppShell.Avalonia.Controls.AppShell ShellControl => Shell;
    internal global::AppShell.Avalonia.Overlays.AppShellOverlayHost OverlayHost => Layers;

    private async void OpenDocument(object? sender, RoutedEventArgs args) =>
        await Session.Navigation.PushAsync(new ShellPageRequest(DocumentBody, DocumentTitle));

    private async void ShowToast(object? sender, RoutedEventArgs args) => await Session.Toasts.Show(ToastText);

    private async void ConfirmAction(object? sender, RoutedEventArgs args)
    {
        if (await Session.Dialogs.ConfirmAsync(ConfirmText))
        {
            await Session.Toasts.Show(ConfirmedText);
        }
    }

    private async void RenameInDialog(object? sender, RoutedEventArgs args) =>
        ApplyRename(await Session.Dialogs.ShowAsync<string, string>(DocumentName.Text!, CreateRenameEditor));

    private async void RenameInToast(object? sender, RoutedEventArgs args) =>
        ApplyRename(await Session.Toasts.ShowAsync<string, string>(DocumentName.Text!, CreateRenameEditor));

    internal Task PopupRenameOperation { get; private set; } = Task.CompletedTask;

    private async void RenameInPopup(object? sender, RoutedEventArgs args)
    {
        PopupRenameOperation = RenameInPopupAsync();
        await PopupRenameOperation;
    }

    private async Task RenameInPopupAsync() =>
        ApplyRename(await Session.Popups.ShowAsync<string, string>(RenameAnchor, DocumentName.Text!, CreateRenameEditor));

    private static RenameEditor CreateRenameEditor(OverlayContext<string, string> context) => new(context);

    private void ApplyRename(OverlayResult<string> result)
    {
        if (result is OverlayResult<string>.Completed completed)
        {
            DocumentName.Text = completed.Value;
        }
    }
}