namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.SampleApp.Examples;

internal static class WindowActions
{
    internal static void Verify(RecipeId id, DemoProbe ui)
    {
        Window? opened = null;
        using var watch = Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) => opened = window);
        try
        {
            ui.Wait(() => ui.Has("A  ·  "), "The first AppShell page never became visible.");
            if (id == RecipeId.DocumentWindow)
            {
                ui.Click("Cost breakdown");
                ui.Wait(() => ui.Has("Equipment · 140,000"), "The estimate breakdown failed to open.");
            }

            if (id == RecipeId.EditorHandoff)
            {
                ui.Enter(ui.All<TextBox>().Single(), "First draft");
                ui.Click("Queue a write from A");
            }

            ui.Click(id == RecipeId.EditorHandoff ? "Transfer rights to B" : "Open B");
            ui.Wait(() => opened is { IsVisible: true }, $"Second window failed to open: {Summary(ui)}");
            var window = opened!;
            var second = new DemoProbe(window, (Control)window.Content!);
            second.Wait(() => second.Has("B  ·  "), "The second AppShell page is blank.");
            switch (id)
            {
                case RecipeId.Reports:
                    Reports(ui, second);
                    break;
                case RecipeId.DocumentWindow:
                    Documents(ui, second);
                    break;
                case RecipeId.WindowFocus:
                    Focus(ui, second);
                    break;
                case RecipeId.WindowDrafts:
                    Drafts(second);
                    break;
                case RecipeId.EditorHandoff:
                    Transfer(ui, second);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(id));
            }

            if (window.IsVisible) second.Click("Close B");
            ui.Wait(() => !window.IsVisible && ui.Has("Session B closed"), "Closing B must leave A alive.");
            if (id == RecipeId.DocumentWindow)
            {
                ui.Expect(ui.Has("Equipment · 140,000"), "Closing the contract lost the estimate page.");
                ui.Click("Back to estimate");
                ui.Wait(() => ui.Has("Estimate 48"), "Estimate history was lost.");
            }

            if (id == RecipeId.EditorHandoff)
            {
                var original = ui.All<TextBox>().Single();
                ui.Expect(!original.IsReadOnly && original.Text == "Revised by B",
                    "Closing B did not return editing rights and text.");
                ui.Click("Run A’s write");
                ui.Expect(ui.Has("A’s write was rejected.") && original.Text == "Revised by B",
                    "An old write overwrote B's text after handback.");
                ui.Enter(original, "Final version");
                ui.Click("Queue a write from A");
                ui.Click("Run A’s write");
                ui.Expect(ui.Has("A’s write was accepted.") && original.Text == "Final version",
                    "A could not write after handback.");
            }
        }
        finally
        {
            if (opened is { IsVisible: true }) opened.Close();
        }
    }

    private static void Reports(DemoProbe a, DemoProbe b)
    {
        var projects = a.All<AppShellOverlayHost>().Single();
        var reports = b.All<AppShellOverlayHost>().Single();
        b.Click("Show notification");
        b.Wait(() => reports.Toasts.Count == 1, "The report toast did not appear.");
        a.Expect(projects.Toasts.Count == 0, "The report notification leaked into projects.");
        a.Window.Activate();
        a.Click("Show notification");
        a.Wait(() => projects.Toasts.Count == 1, "The project toast did not appear.");
        a.Expect(projects.Session!.DefaultToastDuration == TimeSpan.FromSeconds(4) &&
                 reports.Session!.DefaultToastDuration == TimeSpan.FromSeconds(9),
            "The report duration override must affect B only.");
        a.Wait(() => projects.Toasts.Count == 0, "The project notification ignored its 4-second lifetime.");
        b.Expect(reports.Toasts.Count == 1, "The report notification disappeared as early as the project one.");
    }

    private static void Documents(DemoProbe a, DemoProbe b)
    {
        b.Click("Appendix 1");
        b.Wait(() => b.Has("14 days after payment"), "Contract appendix failed to open.");
        a.Expect(a.Has("Equipment · 140,000"), "Opening the appendix changed A's document.");
        b.Click("Back to contract");
        b.Wait(() => b.Has("Contract 128"), "Contract stack did not go back.");
        a.Expect(a.Has("Equipment · 140,000"), "Back in B changed A's document.");
    }

    private static void Focus(DemoProbe a, DemoProbe b)
    {
        b.Window.Activate();
        b.Pump();
        b.Wait(() => b.Has("Streaming") && a.Has("Paused"), $"Only B should stream. A: {Summary(a)} B: {Summary(b)}");
        b.Wait(() => Frames(b) > 0, "B received no data after activation.");
        var paused = Frames(a);
        var before = Frames(b);
        b.Wait(() => Frames(b) > before, "B stopped receiving frames while active.");
        a.Expect(Frames(a) == paused, "Background A kept receiving frames.");
        a.Window.Activate();
        a.Pump();
        a.Wait(() => a.Has("Streaming") && b.Has("Paused"), "Returning to A did not pause B.");
        var frozen = Frames(b);
        a.Wait(() => Frames(a) > paused, "A did not resume.");
        b.Expect(Frames(b) == frozen, "B kept streaming in the background.");
    }

    private static int Frames(DemoProbe pane) => int.Parse(pane.All<TextBlock>()
        .Single(block => block.Text?.StartsWith("Frames received: ", StringComparison.Ordinal) == true)
        .Text!["Frames received: ".Length..]);

    private static void Drafts(DemoProbe b)
    {
        b.Click(b.All<Button>().First(button => Equals(button.Content, "Save")));
        b.Wait(() => b.Has("Unsaved documents: 2 of 3"), "Saving one draft did not decrease the count.");
        b.Click(b.All<CheckBox>().Single());
        b.Click("Close B");
        b.Wait(() => b.Has("Discard changes in all modified documents (2)?"),
            "Expected one prompt for both dirty drafts.");
        b.Click("OK");
        b.Wait(() => b.Has("The estimate changed."), "A stale confirmation incorrectly discarded the edit.");
        b.Expect(b.Window.IsVisible && b.Has("Unsaved documents: 3 of 3"),
            "The simulated edit should make the estimate dirty again.");
        b.Click("Close B");
        b.Wait(() => b.Has("Discard changes in all modified documents (3)?"), "Newer edits were not included.");
        b.Click("Cancel");
        b.Wait(() => b.Has("Close cancelled."), "Cancel should keep all drafts open.");
        b.Click("Close B");
        b.Click("OK");
        b.Wait(() => !b.Window.IsVisible, "A valid confirmation must close B.");
    }

    private static void Transfer(DemoProbe a, DemoProbe b)
    {
        var original = a.All<TextBox>().Single();
        var detached = b.All<TextBox>().Single();
        a.Expect(original.IsReadOnly && !detached.IsReadOnly && detached.Text == "First draft",
            "Ownership transfer lost text or allowed two writers.");
        b.Enter(detached, "Revised by B");
        a.Expect(original.Text == "Revised by B", "The read-only copy did not receive B's edit.");
    }

    private static string Summary(DemoProbe ui) =>
        string.Join(" / ", ui.All<TextBlock>().Select(block => block.Text).Take(12));
}
