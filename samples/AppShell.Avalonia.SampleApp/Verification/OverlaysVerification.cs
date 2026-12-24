namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.SampleApp.ViewModels.Rename;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class OverlaysVerification
{
    private const string EditorError = "The rename editor must display the input and return the edited value.";

    private const string OverlayLifetimeError = "The overlay must complete with the expected dismissal reason.";

    private const string RenamedDocument = "Updated document";

    private const string DiscardedName = "Unsaved name";

    internal static void VerifyOverlays(MainWindow window)
    {
        var host = window.OverlayHost;
        var session = window.Session;
        var dialog = session.Dialogs.ShowAsync<string, string>(SampleVerification.DocumentName,
            static context => new RenameViewModel(context));
        SampleVerification.WaitUntil(() => host.HasDialog);
        EditAndSave(window);
        SampleVerification.Require(
            SampleVerification.Complete(dialog) is OverlayResult<string>.Completed { Value: RenamedDocument },
            EditorError);

        CheckChildForm(window);
        var toast = session.Toasts.ShowAsync<string, string>(SampleVerification.DocumentName,
            static context => new RenameViewModel(context));
        SampleVerification.WaitUntil(() => host.Toasts.Count == 1);
        EditAndSave(window);
        SampleVerification.Require(
            SampleVerification.Complete(toast) is OverlayResult<string>.Completed { Value: RenamedDocument },
            EditorError);

        var anchor = window.GetVisualDescendants().OfType<Control>()
            .Single(control => AppShellOverlayHost.GetPopupAnchor(control) == MainWindow.RenameAnchor);
        VerifyPopupEditor(window, (Button)anchor);

        RenameViewModel? popupEditor = null;
        var lostPopup = session.Popups.ShowAsync<string, string>(MainWindow.RenameAnchor,
            SampleVerification.DocumentName,
            context => popupEditor = new RenameViewModel(context));
        SampleVerification.WaitUntil(() => popupEditor is not null);
        try
        {
            anchor.IsVisible = false;
            SampleVerification.Require(SampleVerification.Complete(lostPopup) is OverlayResult<string>.Closed
            {
                Reason: OverlayDismissal.AnchorUnavailable
            }, OverlayLifetimeError);
        }
        finally
        {
            anchor.IsVisible = true;
        }

        var key = new ToastKey("verification-progress");
        var previous = session.Toasts.ShowAsync(key, SampleVerification.DocumentName);
        SampleVerification.WaitUntil(() => host.Toasts.Count == 1);
        var updated = session.Toasts.ShowAsync(key, RenamedDocument);
        SampleVerification.Require(SampleVerification.Complete(previous) == OverlayDismissal.Replaced &&
                                   host.Toasts is [{ Content: RenamedDocument }], OverlayLifetimeError);
        host.Toasts[0].DismissCommand.Execute(null);
        SampleVerification.Require(SampleVerification.Complete(updated) == OverlayDismissal.Dismissed,
            OverlayLifetimeError);

        var timed = session.Toasts.ShowAsync(SampleVerification.DocumentName, TimeSpan.FromMilliseconds(20));
        SampleVerification.Require(SampleVerification.Complete(timed) == OverlayDismissal.TimedOut,
            OverlayLifetimeError);
        Console.WriteLine("AppShell SampleApp: typed dialog, toast and popup, anchor loss and keyed toasts passed.");
    }

    private static void VerifyPopupEditor(MainWindow window, Button anchor)
    {
        var title = window.GetVisualDescendants().OfType<TextBlock>().Single(control => control.Name == "DocumentName");
        var initialName = title.Text;
        SampleVerification.Require(initialName != RenamedDocument, EditorError);
        Activate(anchor);
        var editor = FindPopupEditor(window);
        SampleVerification.Require(editor.Text == initialName, EditorError);
        EnterName(editor, RenamedDocument);
        Activate(FindEditorButton(editor, "Save"));
        WaitForPopupCompletion(window, editor);
        SampleVerification.Require(title.Text == RenamedDocument, EditorError);

        Activate(anchor);
        editor = FindPopupEditor(window);
        SampleVerification.Require(editor.Text == RenamedDocument, EditorError);
        EnterName(editor, DiscardedName);
        Activate(FindEditorButton(editor, "Cancel"));
        WaitForPopupCompletion(window, editor);
        SampleVerification.Require(title.Text == RenamedDocument, EditorError);
    }

    private static void WaitForPopupCompletion(MainWindow window, TextBox editor)
    {
        var operation = window.PopupRenameOperation;
        SampleVerification.WaitUntil(() => operation.IsCompleted && !editor.IsAttachedToVisualTree());
        operation.GetAwaiter().GetResult();
    }

    private static void CheckChildForm(MainWindow window)
    {
        var host = window.OverlayHost;
        var pending = window.Session.Modals.ShowAsync<string, string>(SampleVerification.DocumentName,
            static context => new RenameViewModel(context));
        SampleVerification.WaitUntil(() => host.HasDialog, EditorError);
        var original = host.Dialog!.Content;
        var editor = FindPopupEditor(window);
        EnterName(editor, DiscardedName);
        Activate(NavigationVerification.VisibleButton(window, "Suggest a name"));
        SampleVerification.WaitUntil(() => host.Dialog?.Content is { } content &&
                                           !ReferenceEquals(content, original), EditorError);
        SampleVerification.Complete(window.Session.Navigation.GoBackAsync());
        SampleVerification.WaitUntil(() => ReferenceEquals(host.Dialog?.Content, original), EditorError);
        SampleVerification.Require(FindPopupEditor(window).Text == DiscardedName, EditorError);
        Activate(NavigationVerification.VisibleButton(window, "Suggest a name"));
        SampleVerification.WaitUntil(() => host.Dialog?.Content is { } content &&
                                           !ReferenceEquals(content, original), EditorError);
        window.UpdateLayout();
        Activate(NavigationVerification.VisibleButton(window, "Use suggestion"));
        SampleVerification.WaitUntil(() => ReferenceEquals(host.Dialog?.Content, original) &&
                                           FindPopupEditor(window).Text != DiscardedName, EditorError);
        var result = FindPopupEditor(window).Text;
        Activate(NavigationVerification.VisibleButton(window, "Save"));
        SampleVerification.Require(SampleVerification.Complete(pending) is OverlayResult<string>.Completed saved &&
                                   saved.Value == result, EditorError);
    }

    private static TextBox FindPopupEditor(Window window)
    {
        TextBox? textBox = null;
        SampleVerification.WaitUntil(() =>
        {
            window.UpdateLayout();
            textBox = window.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(control =>
                control.IsEffectivelyVisible && control.DataContext is RenameViewModel);
            return textBox is not null;
        });
        return textBox!;
    }

    internal static void EnterName(TextBox textBox, string name)
    {
        SampleVerification.Require(textBox.Focus(), EditorError);
        textBox.SelectAll();
        TopLevel.GetTopLevel(textBox)!.KeyTextInput(name);
        SampleVerification.Require(textBox.Text == name, EditorError);
    }

    private static Button FindEditorButton(TextBox textBox, string caption)
    {
        var popup = textBox.GetVisualAncestors().First(control => control is FlyoutPresenter);
        return popup.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, caption));
    }

    internal static void Activate(Button button)
    {
        SampleVerification.Require(button.Focus(), EditorError);
        TopLevel.GetTopLevel(button)!.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
    }

    private static void EditAndSave(Window window)
    {
        TextBox? editor = null;
        SampleVerification.WaitUntil(() =>
        {
            window.UpdateLayout();
            editor = window.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(control =>
                control.IsEffectivelyVisible && control.DataContext is RenameViewModel &&
                control.Text == SampleVerification.DocumentName);
            return editor is not null;
        });
        editor!.Text = RenamedDocument;
        var save = window.GetVisualDescendants().OfType<Button>().Single(button =>
            button.IsEffectivelyVisible && ReferenceEquals(button.DataContext, editor.DataContext) &&
            Equals(button.Content, "Save"));
        save.Command!.Execute(null);
    }
}
