namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.SampleApp.ViewModels;
using global::AppShell.Avalonia.SampleApp.Views;

internal static partial class SampleVerification
{
    private const string EditorError = "The rename editor must display the input and return the edited value.";
    private const string OverlayLifetimeError = "The overlay must complete with the expected dismissal reason.";
    private const string RenamedDocument = "Updated document";
    private const string DiscardedName = "Unsaved name";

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

        var anchor = window.GetVisualDescendants().OfType<Control>()
            .Single(control => AppShellOverlayHost.GetPopupAnchor(control) == MainWindow.RenameAnchor.Value);
        VerifyPopupEditor(window, (Button)anchor);

        RenameEditor? popupEditor = null;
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

    private static void VerifyPopupEditor(MainWindow window, Button anchor)
    {
        var title = window.GetVisualDescendants().OfType<TextBlock>().Single(control => control.Name == "DocumentName");
        var initialName = title.Text;
        Require(initialName != RenamedDocument, EditorError);
        Activate(anchor);
        var editor = FindPopupEditor(window);
        Require(editor.Text == initialName, EditorError);
        EnterName(editor, RenamedDocument);
        Activate(FindEditorButton(editor, "Save"));
        WaitForPopupCompletion(window, editor);
        Require(title.Text == RenamedDocument, EditorError);

        Activate(anchor);
        editor = FindPopupEditor(window);
        Require(editor.Text == RenamedDocument, EditorError);
        EnterName(editor, DiscardedName);
        Activate(FindEditorButton(editor, "Cancel"));
        WaitForPopupCompletion(window, editor);
        Require(title.Text == RenamedDocument, EditorError);
    }

    private static void WaitForPopupCompletion(MainWindow window, TextBox editor)
    {
        var operation = window.PopupRenameOperation;
        WaitUntil(() => operation.IsCompleted && !editor.IsAttachedToVisualTree());
        operation.GetAwaiter().GetResult();
    }

    private static TextBox FindPopupEditor(Window window)
    {
        TextBox? textBox = null;
        WaitUntil(() =>
        {
            window.UpdateLayout();
            textBox = window.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(control =>
                control.IsEffectivelyVisible && control.DataContext is RenameEditor);
            return textBox is not null;
        });
        return textBox!;
    }

    private static void EnterName(TextBox textBox, string name)
    {
        Require(textBox.Focus(), EditorError);
        textBox.SelectAll();
        TopLevel.GetTopLevel(textBox)!.KeyTextInput(name);
        Require(textBox.Text == name, EditorError);
    }

    private static Button FindEditorButton(TextBox textBox, string caption)
    {
        var popup = textBox.GetVisualAncestors().First(control => control is FlyoutPresenter);
        return popup.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, caption));
    }

    private static void Activate(Button button)
    {
        Require(button.Focus(), EditorError);
        TopLevel.GetTopLevel(button)!.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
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
