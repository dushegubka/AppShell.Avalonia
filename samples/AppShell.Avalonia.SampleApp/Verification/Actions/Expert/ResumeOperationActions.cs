namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::Avalonia.Controls;

internal static class ResumeOperationActions
{
    internal static void Verify(DemoProbe ui)
    {
        var title = ui.All<TextBox>().Single();
        ui.Enter(title, "Review drawings");
        ui.Click("Send request");
        ui.Wait(() => ui.Has("Sign in again"), "Session expiry should open a dialog");
        ui.Expect(!ui.Button("Send request").IsEnabled, "A pending request must block duplicate submissions");
        ui.Click("Cancel");
        ui.Wait(() => ui.Has("Sending canceled"), "Cancel should return to the draft");
        ui.Expect(title.Text == "Review drawings" && ui.Has("Requests sent: 0"), "Cancel must preserve the draft");

        ui.Click("Send request");
        ui.Wait(() => ui.Has("Sign in again"), "A canceled login should leave the session expired");
        ui.Click("Sign in and send");
        ui.Wait(() => ui.Has("Requests sent: 1"), "A confirmed request should be sent once");
        ui.Expect(ui.Has("Sent: Review drawings") && !ui.Button("Send request").IsEnabled, "Prevent duplicate sends");
        ui.Click("New request");
        ui.Enter(title, "Review plan");
        ui.Click("Send request");
        ui.Wait(() => ui.Has("Requests sent: 2"), "A fresh session should send directly");
        ui.Expect(ui.Has("Sent: Review plan"), "The next command must use the new draft");

        ui.Click("Expire session");
        ui.Click("New request");
        ui.Expect(!ui.Button("Send request").IsEnabled, "An empty draft cannot be sent");
        ui.Enter(title, "Review contract");
        ui.Click("Send request");
        ui.Wait(() => ui.Has("Sign in again"), "Session expiry should prompt again");
        ui.Click("Cancel");
        ui.Wait(() => ui.Has("Sending canceled"), "Cancel should dismiss the sign-in form");
        ui.Expect(ui.Has("Requests sent: 2") && title.Text == "Review contract",
            "Cancellation must not resend a prior request");
    }
}
