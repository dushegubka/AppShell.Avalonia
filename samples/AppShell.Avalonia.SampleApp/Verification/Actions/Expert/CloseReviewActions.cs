namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Overlays.Hosting;

internal static class CloseReviewActions
{
    internal static void Verify(DemoProbe ui)
    {
        Window? child = null;
        using var watch = Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) => child = window);
        ui.Click("Open editor");
        ui.Wait(() => child is { IsVisible: true }, "Editor did not open");
        var window = child!;
        var editor = new DemoProbe(window, (Control)window.Content!);
        try
        {
            editor.Wait(() => editor.All<TextBox>().Count() == 10, "Missing documents");
            editor.Enter(editor.All<TextBox>().First(), "Final estimate");
            editor.Click("Close editor");
            editor.Wait(() => editor.Has("Save and exit"), "Missing review");
            window.Close();
            editor.Pump();
            editor.Expect(editor.All<AppShellOverlayHost>().Single().HasDialog &&
                          editor.All<Button>().Count(b => b.Content is "Save and exit") == 1, "Duplicate review");
            editor.Click("Cancel");
            editor.Wait(() => !editor.All<AppShellOverlayHost>().Single().HasDialog, "Cancel left a dialog open");
            editor.Expect(editor.All<TextBox>().First().Text == "Final estimate", "Cancel lost edits");
            window.Close();
            editor.Wait(() => editor.Has("Clear selection"), "Window close bypassed review");
            editor.Click("Clear selection");
            var choices = editor.All<CheckBox>().ToList();
            editor.Expect(choices.Count == 11 && choices.All(c => c.IsChecked == false), "Selection did not clear");
            foreach (var choice in choices.Where(c => c.Content is "01" or "03" or "Simulate write failure"))
                choice.IsChecked = true;
            editor.Click("Save and exit");
            editor.Wait(() => editor.Has("Retry"), "Missing write failure");
            editor.Expect(window.IsVisible, "Failed write closed the editor");
            editor.Click("Retry");
            ui.Wait(() => !window.IsVisible && ui.Has("Saved: 2") && ui.Has("Discarded: 8"), "Unexpected exit summary");
            ui.Expect(ui.Has("Final estimate") && ui.Window.IsVisible, "Saved content or owner lost");
        }
        finally
        {
            if (window.IsVisible && editor.Has("Cancel")) editor.Click("Cancel");
        }
    }
}
