namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::Avalonia.Controls;

internal static class AccountIsolationActions
{
    internal static void Verify(DemoProbe ui)
    {
        ui.Root.Width = 320;
        ui.Root.Height = 460;
        ui.Pump();
        ui.Wait(() => ui.Has("Anna · Inbox"), "Anna's inbox missing");
        ui.Click("Pin");
        ui.Expect(ui.Has("Pinned · Meeting agenda"), "The agenda was not pinned");
        ui.Click("Open draft");
        ui.Wait(() => ui.Has("Anna · Draft"), "Draft did not open for Anna");
        var annaDraft = ui.All<TextBox>().Single();
        ui.Enter(annaDraft, "Only Anna");
        ui.Click("Notify");
        ui.Wait(() => ui.Has("Reminder for Anna") && ui.Has("Anna · Sent 1"), "Missing Anna's notification");

        ui.Click("Boris");
        ui.Wait(() => ui.Has("Boris · Inbox"), "Boris inherited Anna's route");
        ui.Expect(ui.Has("Boris · Sent 0") && !ui.Has("Only Anna") && !ui.Has("Reminder for Anna") &&
                  !ui.Has("Unpin"), "Anna's data leaked into Boris's account");
        ui.Click("Open draft");
        ui.Wait(() => ui.Has("Boris · Draft"), "Draft did not open for Boris");
        var borisDraft = ui.All<TextBox>().Single();
        ui.Expect(string.IsNullOrEmpty(borisDraft.Text), "Boris inherited a draft");
        ui.Enter(borisDraft, "Only Boris");
        ui.Click("Notify");
        ui.Wait(() => ui.Has("Reminder for Boris") && ui.Has("Boris · Sent 1"), "Missing Boris's notification");

        ui.Click("Anna");
        ui.Wait(() => ui.Has("Anna · Draft") && ui.Has("Only Anna"), "Lost Anna's navigation or text");
        ui.Expect(!ui.Has("Only Boris") && !ui.Has("Reminder for Boris") && ui.Has("Anna · Sent 1"),
            "Boris's workspace leaked into Anna's account");
        ui.Click("Discard draft");
        ui.Wait(() => ui.Has("Discard this draft?"), "Confirmation did not open");
        ui.Click("Cancel");
        ui.Wait(() => !ui.Has("Discard this draft?") && ui.Has("Only Anna"), "Cancel removed the draft");
        ui.Click("Discard draft");
        ui.Wait(() => ui.Has("Discard this draft?"), "Second confirmation did not open");
        ui.Click("Discard");
        ui.Wait(() => ui.Has("Anna · Inbox") && ui.Has("Unpin") && ui.Has("Pinned · Meeting agenda"),
            "Pin state lost on return");
        ui.Click("Open draft");
        ui.Wait(() => ui.Has("Anna · Draft") && string.IsNullOrEmpty(ui.All<TextBox>().Single().Text),
            "A discarded draft was restored");
        ui.Click("Boris");
        ui.Wait(() => ui.Has("Boris · Draft") && ui.Has("Only Boris") && ui.Has("Boris · Sent 1"),
            "Discarding Anna's draft affected Boris's account");
    }
}
