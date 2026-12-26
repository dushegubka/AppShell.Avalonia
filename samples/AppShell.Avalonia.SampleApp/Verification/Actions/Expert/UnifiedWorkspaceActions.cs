namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal static class UnifiedWorkspaceActions
{
    internal static void Verify(DemoProbe ui)
    {
        Window? opened = null;
        using var watch = Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) => opened = window);
        try
        {
            ui.Wait(() => ui.Has("Dispatch #427"), "Dispatch did not load");
            var shell = ui.All<Shell>().Single();
            ui.Expect(shell.Drawers.Count == 4, "Expected four workspace drawers");
            ui.Wait(() => shell.IsNavigationEffectivelyVisible && ui.Has("Schedule") && ui.Has("Approved"),
                "No visible workspace menu");
            shell.SelectedIndex = 1;
            ui.Wait(() => ui.Has("Today's schedule"), "Schedule region did not load");
            ui.Click("Loading plan");
            ui.Wait(() => ui.Has("Loading #427"), "Schedule details did not open");
            shell.SelectedIndex = 0;
            ui.Wait(() => ui.Has("Dispatch #427"), "Schedule replaced the dispatch stack");
            ui.Click("Queue");
            ui.Wait(() => ui.Has("Choose a dispatch"), "Queue did not open");
            ui.Click("#428  ·  Studio");
            ui.Wait(() => ui.Has("Dispatch #428") && shell.Drawers.All(d => !d.IsOpen), "Selection was lost");

            ui.Click("Route");
            ui.Wait(() => ui.Has("Destination") && ui.All<TextBox>().Any(), "Route form did not open");
            var destination = ui.All<TextBox>().Single();
            ui.Enter(destination, " ");
            ui.Click("Apply");
            ui.Expect(ui.Has("Enter a destination"), "Empty route was accepted");
            ui.Enter(destination, "North Pier");
            ui.Click("Apply");
            ui.Wait(() => ui.Has("North Pier") && shell.Drawers.All(d => !d.IsOpen), "Route did not reach the page");

            ui.Click("Details");
            ui.Wait(() => ui.Has("Packing slip"), "Details did not open");
            ui.Click("View contents");
            ui.Wait(() => ui.Has("Packing list #428"), "Region did not open its detail page");
            ui.Click("Back to dispatch");
            ui.Wait(() => ui.Has("Dispatch #428") && ui.Has("North Pier"), "Back lost the order");
            shell.SelectedIndex = 1;
            ui.Wait(() => ui.Has("Loading #427"), "Switching a dispatch reset the schedule region");
            ui.Click("Back to schedule");
            ui.Wait(() => ui.Has("Today's schedule"), "Schedule did not return to its list");
            shell.SelectedIndex = 0;
            ui.Wait(() => ui.Has("Dispatch #428"), "Schedule changed the selected dispatch");
            var wide = shell.NavigationMenu;
            ui.Window.Width = 640;
            ui.Wait(() => shell.NavigationMenu == global::AppShell.Avalonia.Controls.NavigationMenu.Rail &&
                          ui.Has("North Pier"), "The middle layout failed to use a rail.");
            ui.Window.Width = 320;
            ui.Wait(() => shell.NavigationMenu == global::AppShell.Avalonia.Controls.NavigationMenu.Bar &&
                          ui.Has("North Pier"), "Menu did not adapt");
            ui.Click("Route");
            ui.Wait(() => ui.All<TextBox>().Any(), "Route was inaccessible in the narrow workspace");
            ui.Enter(ui.All<TextBox>().Single(), "Discard this destination");
            ui.Click("Close");
            ui.Wait(() => shell.Drawers.All(d => !d.IsOpen) && ui.Has("North Pier"), "Cancelling changed the route");
            ui.Window.Width = 990;
            ui.Wait(() => shell.NavigationMenu == wide, "Wide menu was not restored");

            foreach (var approved in new[] { false, true })
            {
                opened = null;
                ui.Click("Review in window B");
                ui.Wait(() => opened is { IsVisible: true }, "The review window did not appear");
                var window = opened!;
                var review = new DemoProbe(window, (Control)window.Content!);
                review.Wait(() => review.Has("North Pier") && review.Has("#428"), "Incorrect dispatch sent to B");
                review.Click("Approve");
                review.Expect(review.Has("Enter a reviewer name") && window.IsVisible, "Unsigned route was approved");
                review.Enter(review.All<TextBox>().Single(), "Taylor");
                review.Click(approved ? "Approve" : "Cancel");
                ui.Wait(() => !window.IsVisible && ui.Has(approved ? "Approved by Taylor" : "Review cancelled"),
                    "Review result did not reach A");
                ui.Expect(ui.Has("North Pier"), "Closing B discarded the route");
            }

            shell.SelectedIndex = 2;
            ui.Wait(() => ui.Has("Approved dispatches") && ui.Has("Approved by Taylor") && ui.Has("North Pier"),
                "The approved shipment did not reach the shared board");
            ui.Click("Open at desk");
            ui.Wait(() => ui.Has("Dispatch #428"), "Opening the reviewed dispatch failed");
            ui.Click("Activity");
            ui.Wait(() => ui.Has("Approved by Taylor") && ui.Has("Review cancelled"), "Activity is incomplete");
            ui.Click("Close");
            ui.Wait(() => shell.Drawers.All(d => !d.IsOpen), "Activity did not close");

            opened = null;
            ui.Click("Review in window B");
            ui.Wait(() => opened is { IsVisible: true }, "Could not reopen the reviewer");
            var pending = opened!;
            var oldRoute = new DemoProbe(pending, (Control)pending.Content!);
            oldRoute.Wait(() => oldRoute.Has("North Pier"), "Second review missed the saved route");
            ui.Click("Route");
            ui.Wait(() => ui.Has("Destination") && ui.All<TextBox>().Any(),
                "The first window was blocked by the second");
            ui.Enter(ui.All<TextBox>().Single(), "South Pier");
            ui.Click("Apply");
            ui.Wait(() => ui.Has("South Pier"), "Concurrent address edit failed");
            oldRoute.Enter(oldRoute.All<TextBox>().Single(), "Morgan");
            oldRoute.Click("Approve");
            ui.Wait(() => ui.Has("Destination changed") && ui.Has("South Pier"), "Stale approval was not rejected");
            // The activity drawer keeps historical approvals while its closing animation runs.
            var labels = ui.All<TextBlock>().Select(label => label.Text).ToArray();
            ui.Expect(labels.Contains("Approved: 0/3") && labels.Contains("Awaiting review") &&
                      !labels.Contains("Approved by Morgan") && !labels.Contains("Approved by Taylor"),
                "A changed route retained approval");
            shell.SelectedIndex = 2;
            ui.Wait(() => ui.Has("Approved dispatches") && !ui.All<Button>().Any(b => b.Content is "Open at desk"),
                "The old route remained on the approval board");
        }
        finally
        {
            if (opened is { IsVisible: true })
                opened.Close();
        }
    }
}
