namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.SampleApp.ViewModels;
using global::AppShell.Avalonia.SampleApp.Views;

internal static partial class SampleVerification
{
    private const string EditorError = "The rename editor must display the input and return the edited value.";
    private const string OverlayLifetimeError = "The overlay must complete with the expected dismissal reason.";
    private const string RenamedDocument = "Updated document";

    private static void VerifyOverlays(MainWindow window)
    {
        var host = window.OverlayHost;
        var session = window.Session;
        var dialog = session.Dialogs.ShowAsync<string, string>(DocumentName, static context => new RenameEditor(context));
        WaitUntil(() => host.HasDialog);
        EditAndSave(window);
        Require(Complete(dialog) is OverlayResult<string>.Completed { Value: RenamedDocument }, EditorError);

        var toast = session.Toasts.ShowAsync<string, string>(DocumentName, static context => new RenameEditor(context));
        WaitUntil(() => host.Toasts.Count == 1);
        EditAndSave(window);
        Require(Complete(toast) is OverlayResult<string>.Completed { Value: RenamedDocument }, EditorError);

        RenameEditor? popupEditor = null;
        var popup = session.Popups.ShowAsync<string, string>(MainWindow.RenameAnchor, DocumentName,
            context => popupEditor = new RenameEditor(context));
        WaitUntil(() => popupEditor is not null);
        Require(!popup.IsCompleted && popupEditor!.Name == DocumentName, EditorError);
        popupEditor!.Name = RenamedDocument;
        popupEditor.Save.Execute(null);
        Require(Complete(popup) is OverlayResult<string>.Completed { Value: RenamedDocument }, EditorError);

        var anchor = window.GetVisualDescendants().OfType<Control>()
            .Single(control => AppShellOverlayHost.GetPopupAnchor(control) == MainWindow.RenameAnchor.Value);
        popupEditor = null;
        var lostPopup = session.Popups.ShowAsync<string, string>(MainWindow.RenameAnchor, DocumentName,
            context => popupEditor = new RenameEditor(context));
        WaitUntil(() => popupEditor is not null);
        try
        {
            anchor.IsVisible = false;
            Require(Complete(lostPopup) is OverlayResult<string>.Closed
                { Reason: OverlayDismissal.AnchorUnavailable }, OverlayLifetimeError);
        }
        finally
        {
            anchor.IsVisible = true;
        }

        var key = new ToastKey("verification-progress");
        var previous = session.Toasts.Show(key, DocumentName);
        WaitUntil(() => host.Toasts.Count == 1);
        var updated = session.Toasts.Show(key, RenamedDocument);
        Require(Complete(previous) == OverlayDismissal.Replaced &&
            host.Toasts is [{ Content: RenamedDocument }], OverlayLifetimeError);
        host.Toasts[0].DismissCommand.Execute(null);
        Require(Complete(updated) == OverlayDismissal.Dismissed, OverlayLifetimeError);

        var timed = session.Toasts.Show(DocumentName, TimeSpan.FromMilliseconds(20));
        Require(Complete(timed) == OverlayDismissal.TimedOut, OverlayLifetimeError);
        Console.WriteLine("AppShell SampleApp: typed dialog, toast and popup, anchor loss and keyed toasts passed.");
    }

    private static void EditAndSave(Window window)
    {
        TextBox? editor = null;
        WaitUntil(() =>
        {
            window.UpdateLayout();
            editor = window.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(control =>
                control.IsEffectivelyVisible && control.DataContext is RenameEditor && control.Text == DocumentName);
            return editor is not null;
        });
        editor!.Text = RenamedDocument;
        var save = window.GetVisualDescendants().OfType<Button>().Single(button =>
            button.IsEffectivelyVisible && ReferenceEquals(button.DataContext, editor.DataContext) &&
            Equals(button.Content, "Save"));
        save.Command!.Execute(null);
    }
}
