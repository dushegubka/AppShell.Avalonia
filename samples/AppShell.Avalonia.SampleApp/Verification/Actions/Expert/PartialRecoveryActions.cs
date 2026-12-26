namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::Avalonia.Controls;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal static class PartialRecoveryActions
{
    internal static void Verify(DemoProbe ui)
    {
        const string Draft = "Deliver on Friday · gate 7";
        ui.Click("Open order");
        ui.Wait(() => ui.Has("Edit the note and open the invoice in the details region.") &&
                      ui.All<TextBox>().Any(), "Order editor did not open.");
        ui.Enter(ui.All<TextBox>().Single(), Draft);
        ui.Click("Open invoice");
        ui.Wait(() => ui.Has("Save a snapshot.") && ui.Has("Invoice #408"), "The nested invoice did not open.");
        var original = ui.All<Shell>().Single().Session;
        ui.Click("Save and interrupt");
        ui.Wait(() => ui.Has("Restore all"), "No recovery choices after saving.");
        ui.Expect(!ui.All<Shell>().Any(), "The previous workspace remained attached.");

        ui.Click("No region");
        ui.Wait(() => ui.Has("HostUnavailable") && ui.Has("details"), "The missing nested host was not reported.");
        ui.Expect(!ReferenceEquals(original, ui.All<Shell>().Single().Session) &&
                  ui.Has("Partial restore") && ui.All<TextBox>().Single().Text == Draft &&
                  !ui.Has("Invoice #408"), "The partial result must retain the order only.");
        ui.Enter(ui.All<TextBox>().Single(), "Unsaved after restart");

        ui.Click("Page removed");
        ui.Wait(() => ui.Has("UnknownPage") && ui.Has("invoice") && ui.Has("Page missing"),
            "The removed page did not fail validation.");
        ui.Expect(!ui.All<TextBox>().Any(), "A missing key changed the new stack.");

        ui.Click("Version 2");
        ui.Wait(() => ui.Has("Version mismatch") && ui.Has("invoice") && ui.Has("UnknownPage"),
            "The v1 snapshot was not distinguished from a missing page.");
        ui.Expect(!ui.All<TextBox>().Any(), "The v1 snapshot partially opened under v2.");

        ui.Window.Width = 320;
        ui.Pump(40);
        var previous = ui.All<Shell>().Single().Session;
        ui.Click("Restore all");
        ui.Wait(() => ui.Has("Completed") && ui.Has("Invoice #408") &&
                      ui.All<TextBox>().Any(box => box.Text == Draft),
            "Retry did not recover the saved note and its child invoice.");
        ui.Expect(!ReferenceEquals(previous, ui.All<Shell>().Single().Session), "Retry reused a failed session.");
        var changed = ui.All<TextBox>().Single();
        ui.Enter(changed, "Unsaved after full recovery");
        ui.Click("Restore all");
        ui.Wait(() => !ReferenceEquals(changed, ui.All<TextBox>().SingleOrDefault()) &&
                      ui.All<TextBox>().Any(input => input.Text == Draft) && ui.Has("Invoice #408"),
            "Repeated recovery used the edited stack, not the original snapshot.");
        ui.Click("Start over");
        ui.Wait(() => ui.Has("Open order") && !ui.Has("Restore all"), "Start over did not clear the snapshot.");
    }
}
