namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal static class BranchWizardActions
{
    internal static void Verify(DemoProbe ui)
    {
        var shell = ui.Root.GetVisualDescendants().OfType<Shell>().Single();
        var section = shell.SelectedSection ?? throw new InvalidOperationException("Wizard section missing.");

        IEnumerable<T> Visible<T>() where T : Control =>
            ui.Root.GetVisualDescendants().OfType<T>().Where(item => item.IsEffectivelyVisible);

        bool Shows(string text) =>
            Visible<TextBlock>().Any(label => label.Text?.Contains(text, StringComparison.Ordinal) == true);

        void Step(string action, string expected, int depth)
        {
            var button = Visible<Button>().SingleOrDefault(item => Equals(item.Content, action));
            ui.Expect(button != null, $"Missing wizard action '{action}'");
            ui.Click(button!);
            ui.Wait(() => Shows(expected) && section.StackDepth == depth,
                $"'{action}' should show '{expected}' at depth {depth}");
        }

        TextBox Input() => Visible<TextBox>().Single();

        Step("Continue", "Enter your name", 1);
        ui.Enter(Input(), "Ada");
        Step("Continue", "Attendance", 2);
        var origin = section.CurrentPage;
        Step("In the studio", "Travel to the studio", 3);
        Step("Shuttle", "Pickup stop", 4);
        Step("From the station", "Review booking", 5);
        ui.Expect(Shows("Ada") && Shows("Station · 09:00"), "Missing studio booking details");
        Step("Back", "Pickup stop", 4);
        Step("From downtown", "Downtown · 09:15", 5);
        ui.Expect(!Shows("Station · 09:00"), "Old pickup still appears after changing the stop");
        Step("Change format", "Attendance", 2);
        ui.Expect(ReferenceEquals(origin, section.CurrentPage), "The original format page was recreated");

        Step("Online", "Invitation email", 3);
        ui.Enter(Input(), "ada@");
        Step("Review", "Enter a valid email address", 3);
        ui.Enter(Input(), "ada@example.test");
        Step("Review", "Review booking", 4);
        ui.Expect(Shows("Ada") && Shows("ada@example.test") && !Shows("09:15") && !Shows("Shuttle"),
            "Online review has stale travel data or missing contact details");
        Step("Back", "Invitation email", 3);
        ui.Expect(Input().Text == "ada@example.test", "Back should retain the current branch draft");
        Step("Review", "Review booking", 4);
        Step("Change format", "Attendance", 2);
        Step("In the studio", "Travel to the studio", 3);
        Step("Shuttle", "Pickup stop", 4);
        ui.Expect(!Shows("Previous choice") && !Shows("Downtown · 09:15"),
            "Old pickup returned after switching formats");
        Step("Back", "Travel to the studio", 3);
        Step("On my own", "Review booking", 4);
        ui.Expect(!Shows("ada@example.test") && !Shows("09:15") && Shows("Independent travel"),
            "Independent travel includes an obsolete stop or email");
        Step("Change format", "Attendance", 2);
        Step("Online", "Invitation email", 3);
        ui.Expect(string.IsNullOrEmpty(Input().Text), "Previous online address leaked into a new branch");
        ui.Enter(Input(), "ada@studio.test");
        Step("Review", "ada@studio.test", 4);
        Step("Confirm", "Booking confirmed", 1);
        ui.Expect(!shell.ShellNavigation.Current.CanGoBack && Shows("ada@studio.test") && Shows("Ada"),
            "The receipt must be the only page and show the final input");

        ui.Window.Width = 320;
        ui.Window.Height = 500;
        ui.Pump();
        Step("New booking", "Participant name", 1);
        ui.Expect(string.IsNullOrEmpty(Input().Text), "A new booking must have an empty name");
        ui.Enter(Input(), "Eve");
        Step("Continue", "Attendance", 2);
        Step("In the studio", "Travel to the studio", 3);
        Step("Shuttle", "Pickup stop", 4);
        Step("From downtown", "Review booking", 5);
        var form = Visible<ScrollViewer>().First();
        ui.Expect(form.Extent.Width <= form.Viewport.Width + 1, "Narrow review has horizontal overflow");
        Step("Cancel", "Participant name", 1);
        ui.Expect(string.IsNullOrEmpty(Input().Text) && !shell.ShellNavigation.Current.CanGoBack,
            "Cancelled booking is still accessible");
    }
}
