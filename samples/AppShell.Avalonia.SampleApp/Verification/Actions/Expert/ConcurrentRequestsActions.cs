namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

internal static class ConcurrentRequestsActions
{
    internal static void Verify(DemoProbe ui)
    {
        ui.Click("Open link");
        ui.Wait(() => ui.Has("Loading ticket 42"), "Link did not enter the page factory.");
        ui.Click("Open ticket 42");
        ui.Wait(() => ui.Has("User · Ignored"), "Duplicate was not ignored.");
        ui.Click("Continue");
        ui.Wait(() => ui.Has("Link · Opened") && ui.Has("Ticket 42 · Delivery"), "Link did not open.");
        ui.Click("Back one page");
        ui.Wait(() => ui.Has("Ticket list"), "Duplicate created a second page.");
        ui.Click("Open link");
        ui.Click("Open ticket 73");
        ui.Expect(ui.Has("User · Ticket 73") && ui.Has("Ticket list"), "Request 73 should wait behind link 42.");
        ui.Click("Continue");
        ui.Wait(() => ui.Has("Link · Opened") && ui.Has("User · Completed") && ui.Has("Ticket 73 · Returns"),
            "The queued request did not open after the link.");
        ui.Click("Back one page");
        ui.Wait(() => ui.Has("Ticket 42 · Delivery"), "The linked page was lost.");
        ui.Click("Back one page");
        ui.Click("Open link");
        ui.Click("Open ticket 73");
        ui.Click("Cancel link");
        ui.Wait(() => ui.Has("Link · Cancelled") && ui.Has("User · Completed") && ui.Has("Ticket 73 · Returns"),
            "Cancelling the active link prevented the queued request.");
        ui.Click("Back one page");
        ui.Wait(() => ui.Has("Ticket list"), "Cancelled link created a page.");

        ui.Click("Open link");
        ui.Click("Open ticket 42");
        ui.Click("Cancel link");
        ui.Wait(() => ui.Has("Link · Cancelled") && ui.Has("User · Ignored") && ui.Has("Ticket list"),
            "The duplicate should not start again after cancellation.");
        ui.Expect(!ui.Button("Back one page").IsEffectivelyEnabled && ui.Button("Open link").IsEffectivelyEnabled,
            "The list should be ready for a new opening.");
    }
}
