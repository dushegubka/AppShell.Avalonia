namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::Avalonia.Controls;

internal static class TriplePaneActions
{
    internal static void Verify(DemoProbe ui)
    {
        ui.Wait(() => ui.Has("Projects") && ui.Has("Documents") && ui.Has("Editor"),
            "The wide layout must open all three regions.");
        ui.Expect(ui.Has("Tickets"), "The document list is missing its ticket entry.");
        ui.Click("Tickets");
        ui.Wait(() => ui.Has("Trip · Tickets"), "The selected ticket did not reach the editor.");
        var draft = ui.All<TextBox>().Single();
        ui.Enter(draft, "Platform 7");
        ui.Click("Phone");
        ui.Wait(() => !ui.Has("Projects") && !ui.Has("Documents") && ui.Has("Platform 7"),
            "Compact mode lost the active draft or left another pane visible.");
        ui.Click("Preview");
        ui.Wait(() => ui.Has("Print preview") && ui.Has("Platform 7"), "Preview did not display the updated draft.");
        ui.Click("Back");
        ui.Wait(() => draft.IsEffectivelyVisible && draft.Text == "Platform 7", "Back skipped the original editor.");
        ui.Click("Back");
        ui.Wait(() => ui.Has("Documents") && !ui.Has("Editor"), "Back did not return to the document list.");
        ui.Click("Back");
        ui.Wait(() => ui.Has("Projects") && !ui.Has("Documents"), "Back did not reach the project list.");
        ui.Click("Trip");
        ui.Wait(() => ui.Has("Documents"), "The same project should still reopen its document list.");
        ui.Click("Back");
        ui.Wait(() => ui.Has("Projects"), "Back did not return to projects.");
        ui.Click("Meeting");
        ui.Wait(() => ui.Has("Documents") && ui.Has("Meeting"), "The project did not change.");
        ui.Click("Plan");
        ui.Wait(() => ui.Has("Meeting · Plan") && !ui.Has("Platform 7"),
            "The previous project leaked into this draft.");
        ui.Click("Back");
        ui.Wait(() => ui.Has("Documents"), "The meeting document list is missing.");
        ui.Click("Back");
        ui.Wait(() => ui.Has("Projects"), "The project list is missing.");
        ui.Click("Trip");
        ui.Wait(() => ui.Has("Documents"), "Cannot return to Trip.");
        ui.Click("Tickets");
        ui.Wait(() => ui.All<TextBox>().Single().Text == "Platform 7", "The draft was reset after switching projects.");
        var wide = ui.Window.Width;
        ui.Window.Width = 380;
        ui.Click("Auto");
        ui.Wait(() => ui.Has("Platform 7") && !ui.Has("Projects") && !ui.Has("Documents"),
            "A narrow viewport should keep the selected editor under Auto.");
        ui.Click("Preview");
        ui.Wait(() => ui.Has("Print preview"), "The compact preview did not open.");
        ui.Window.Width = wide;
        ui.Wait(() => ui.Has("Projects") && ui.Has("Documents") && ui.Has("Print preview") && ui.Has("Platform 7"),
            "Expanding the window should preserve the editor's local stack.");
        ui.Click("Back");
        ui.Wait(() => ui.Has("Projects") && ui.Has("Documents") && ui.Has("Platform 7") && !ui.Has("Print preview"),
            "Returning to the wide layout lost a pane or the edited draft.");
        ui.Click("Archive");
        ui.Wait(() => ui.Has("Past projects") && ui.Has("Documents"), "The archive replaced another pane.");
        ui.Click("Details");
        ui.Wait(() => ui.Has("Folder details") && ui.Has("Past projects") && ui.Has("Platform 7"),
            "The document stack did not open independently.");
        ui.Click("Back");
        ui.Wait(() => ui.Has("Past projects") && ui.Has("Documents") && !ui.Has("Folder details"),
            "Back should only pop the active middle pane.");
        ui.Click("To folders");
        ui.Wait(() => ui.Has("Projects") && ui.Has("Documents") && ui.Has("Platform 7") && !ui.Has("Past projects"),
            "The project stack did not restore the list independently.");
    }
}
