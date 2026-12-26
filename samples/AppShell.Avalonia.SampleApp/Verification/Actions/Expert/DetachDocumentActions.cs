namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Navigation.Windows;
using global::AppShell.Avalonia.Overlays.Hosting;

internal static class DetachDocumentActions
{
    internal static void Verify(DemoProbe ui)
    {
        Window? opened = null;
        using var watch = Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) => opened = window);
        var original = ui.All<TextBox>().Single();
        ui.Enter(original, "Deliver 24 chairs by Friday.");
        original.SelectionStart = 8;
        original.SelectionEnd = 10;
        try
        {
            ui.Click("Detach document");
            ui.Wait(() => opened is { IsVisible: true }, "The editor did not open in a real window.");
            var editor = opened!;
            var released = editor.WhenShellWindowClosedAsync();
            var detached = new DemoProbe(editor, (Control)editor.Content!);
            detached.Wait(() => detached.All<TextBox>().Any(), "The detached document page is blank.");
            var input = detached.All<TextBox>().Single();
            var firstSession = ui.All<AppShellOverlayHost>().Single().Session;
            var secondSession = detached.All<AppShellOverlayHost>().Single().Session;
            ui.Expect(firstSession is not null && secondSession is not null && firstSession != secondSession,
                "The document editor must use its own session.");
            ui.Expect(original.IsReadOnly && !input.IsReadOnly && input.Text == "Deliver 24 chairs by Friday." &&
                      input.SelectedText == "24", "Opening the window lost draft text, selection, or write ownership.");

            ui.Window.Activate();
            ui.Click("Switch to B");
            ui.Expect(opened == editor && editor.IsVisible && !released.IsCompleted,
                "Switching to B opened a second writer or released the active scope.");

            detached.Enter(input, "Deliver 30 chairs by Tuesday.");
            detached.Click("Close window");
            detached.Wait(() => detached.Has("Return the edited draft to A?"), "Dirty close skipped confirmation.");
            editor.Close();
            detached.Pump();
            detached.Expect(
                editor.IsVisible && detached.All<Button>().Count(button => Equals(button.Content, "Keep editing")) == 1,
                "A repeated close created a second prompt or bypassed the first one.");
            detached.Click("Keep editing");
            detached.Wait(() => !detached.Has("Return the edited draft to A?"), "Cancel did not dismiss the prompt.");
            detached.Expect(editor.IsVisible && !released.IsCompleted && original.IsReadOnly &&
                            original.Text == "Deliver 24 chairs by Friday." &&
                            input.Text == "Deliver 30 chairs by Tuesday.",
                "Cancel disposed the editor, copied unsent edits, or lost the draft.");

            detached.Enter(input, "Deliver 32 chairs by Wednesday.");
            input.SelectionStart = 8;
            input.SelectionEnd = 10;
            detached.Click("Return with edits");
            ui.Wait(() => released.IsCompletedSuccessfully && !original.IsReadOnly,
                "Returning the document did not release its window scope.");
            ui.Expect(!editor.IsVisible && original.Text == "Deliver 32 chairs by Wednesday." &&
                      original.SelectedText == "32", "Returning to A did not restore the final edit and selection.");

            ui.Click("Detach document");
            ui.Wait(() => opened is { IsVisible: true } && opened != editor, "Reopen reused a closed window.");
            var reopened = opened!;
            var fresh = new DemoProbe(reopened, (Control)reopened.Content!);
            fresh.Wait(() => fresh.All<TextBox>().Any(), "Reopened editor has no input.");
            var next = fresh.All<TextBox>().Single();
            fresh.Expect(next.Text == "Deliver 32 chairs by Wednesday." &&
                         fresh.All<AppShellOverlayHost>().Single().Session != secondSession,
                "A new scope reused the disposed session or loaded an older draft.");
            fresh.Enter(next, "Deliver 35 chairs by Saturday.");
            reopened.Close();
            fresh.Wait(() => fresh.Has("Return the edited draft to A?"),
                "The title-bar close bypassed draft protection.");
            fresh.Click("Return draft");
            ui.Wait(
                () => !reopened.IsVisible && !original.IsReadOnly && original.Text == "Deliver 35 chairs by Saturday.",
                "Native close with confirmation did not hand the latest draft back to A.");

            ui.Enter(original, "");
            ui.Click("Detach document");
            ui.Wait(() => opened is { IsVisible: true } && opened != reopened, "An empty draft did not detach.");
            var blank = opened!;
            var empty = new DemoProbe(blank, (Control)blank.Content!);
            empty.Wait(() => empty.All<TextBox>().Any(), "The empty draft lost its editor.");
            empty.Expect(string.IsNullOrEmpty(empty.All<TextBox>().Single().Text),
                "An empty draft restored sample text.");
            blank.Close();
            ui.Wait(() => !blank.IsVisible && !original.IsReadOnly && string.IsNullOrEmpty(original.Text),
                "Closing an unchanged draft prompted or restored stale text.");
        }
        finally
        {
            if (opened is { IsVisible: true }) opened.Close();
        }
    }
}
