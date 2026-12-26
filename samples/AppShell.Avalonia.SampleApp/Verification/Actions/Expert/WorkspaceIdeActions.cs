namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::Avalonia.Controls;

internal static class WorkspaceIdeActions
{
    internal static void Verify(DemoProbe ui)
    {
        ui.Click("Open index.html");
        WaitFor(ui, "Shop / index.html");
        ui.Enter(ui.All<TextBox>().Single(), "");
        ui.Click("Save");
        WaitFor(ui, "Enter a title before saving.");
        ui.Enter(ui.All<TextBox>().Single(), "April sale");
        ui.Click("Preview");
        WaitFor(ui, "Title: April sale");

        ui.Click("History");
        ui.Click("Open commit #42");
        WaitFor(ui, "Shop · Commit #42");

        ui.Click("Blog");
        WaitFor(ui, "Blog / files");
        ui.Click("Open index.html");
        WaitFor(ui, "Blog / index.html");
        ui.Expect(ui.All<TextBox>().Single().Text == "Travel notes", "Shop draft leaked into Blog");
        ui.Enter(ui.All<TextBox>().Single(), "Spring trips");
        ui.Click("Save");
        WaitFor(ui, "Saved: Spring trips");

        var desktop = ui.Window.Width;
        ui.Window.Width = 320;
        ui.Pump();
        ui.Click("Shop");
        WaitFor(ui, "Shop · Commit #42");
        ui.Click("Files");
        WaitFor(ui, "Title: April sale");
        ui.Expect(ui.All<TextBox>().Single().Text == "April sale", "Editor lost the unsaved title");
        ui.Click("Close file");
        WaitFor(ui, "Save or discard your edits first");
        ui.Expect(ui.All<TextBox>().Single().Text == "April sale", "Refused close should keep the draft open");
        ui.Click("Discard");
        WaitFor(ui, "Title: Summer sale");
        ui.Click("Close file");
        WaitFor(ui, "Shop / files");
        ui.Window.Width = desktop;
        ui.Pump();

        ui.Click("History");
        WaitFor(ui, "Shop · Commit #42");
        ui.Click("Back to history");
        WaitFor(ui, "Open commit #42");
        ui.Click("Blog");
        WaitFor(ui, "Blog / index.html");
        ui.Expect(ui.All<TextBox>().Single().Text == "Spring trips", "Blog must retain its own saved state");
        ui.Click("Close file");
        WaitFor(ui, "Blog / files");
        ui.Click("Open index.html");
        ui.Expect(ui.All<TextBox>().Single().Text == "Spring trips", "Reopening a saved file lost the title");
    }

    private static void WaitFor(DemoProbe ui, string text) =>
        ui.Wait(() => ui.Has(text), $"Missing workspace state: {text}");
}
