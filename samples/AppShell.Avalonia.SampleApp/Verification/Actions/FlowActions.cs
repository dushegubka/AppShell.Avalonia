namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::AppShell.Avalonia.SampleApp.Examples;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal static class FlowActions
{
    internal static void Verify(RecipeId id, DemoProbe ui)
    {
        var shell = ui.Root.GetVisualDescendants().OfType<Shell>().Single();
        var section = shell.SelectedSection ?? throw new InvalidOperationException($"{id}: missing selected section");
        var nav = shell.ShellNavigation;

        IEnumerable<T> Visible<T>() where T : Control =>
            ui.Root.GetVisualDescendants().OfType<T>().Where(item => item.IsEffectivelyVisible);

        bool Shows(string expected) =>
            Visible<TextBlock>()
                .Any(label => label.Text?.Contains(expected, StringComparison.OrdinalIgnoreCase) == true) ||
            Visible<Button>().Any(button => Equals(button.Content, expected));

        void Step(string action, string expected)
        {
            var button = Visible<Button>().SingleOrDefault(candidate => Equals(candidate.Content, action));
            ui.Expect(button is not null, $"{id}: '{action}' is missing");
            ui.Click(button!);
            ui.Wait(() => Shows(expected), $"{id}: '{action}' should show '{expected}'");
        }

        TextBox Input() => Visible<TextBox>().Single();

        void Depth(int expected) => ui.Expect(section.StackDepth == expected,
            $"{id}: expected depth {expected}, found {section.StackDepth}");

        void IsRoot()
        {
            Depth(1);
            ui.Expect(!nav.Current.CanGoBack, $"{id}: previous pages are still reachable");
        }

        void Toggle()
        {
            var check = Visible<CheckBox>().Single();
            var previous = check.IsChecked;
            ui.Click(check);
            ui.Wait(() => check.IsChecked != previous, $"{id}: checkbox state unchanged");
        }

        switch (id)
        {
            case RecipeId.Checkout:
                Step("Delivery", "Store pickup");
                Step("Payment", "Sample order");
                Depth(3);
                Step("Pay", "Receipt #174");
                IsRoot();
                Step("New order", "Basket");
                IsRoot();
                break;
            case RecipeId.Signup:
                Step("Start", "Your name");
                Step("Enter address", "Enter a name");
                ui.Enter(Input(), "Ada");
                Step("Enter address", "Participant · Ada");
                ui.Enter(Input(), "Maple");
                Step("Back", "Your name");
                ui.Expect(Input().Text == "Ada", "Signup lost the name on Back");
                ui.Enter(Input(), "Eve");
                Step("Enter address", "Participant · Eve");
                ui.Expect(Input().Text == "Maple", "Signup lost the address after renaming");
                Step("Start another signup", "Your name");
                ui.Expect(string.IsNullOrEmpty(Input().Text), "New signup inherited an old name");
                break;
            case RecipeId.SkipStep:
                Step("Digital", "delivery skipped");
                Depth(2);
                Step("Edit selection", "Book a ticket");
                Step("Paper", "Courier delivery tomorrow");
                Step("Review order", "Paper ticket");
                Depth(3);
                Step("Edit selection", "Courier delivery tomorrow");
                break;
            case RecipeId.ReturnOrigin:
                Step("Open second catalog", "Catalog · 2");
                ui.Enter(Input(), "Blue");
                Step("Compare", "20 L or 35 L");
                Step("Details", "Hiking backpack");
                Depth(4);
                Step("Finish", "Catalog · 2");
                Depth(2);
                ui.Expect(Input().Text == "Blue", "Wrong catalog instance after Finish");
                break;
            case RecipeId.ReuseItem:
            case RecipeId.AccountKeys:
                var warehouse = id == RecipeId.ReuseItem;
                var kind = warehouse ? "Warehouse" : "Company";
                Step($"{kind} A · № {(warehouse ? 42 : 17)}", "Instance 1");
                var original = Input();
                ui.Enter(original, "54");
                Step("Open log", "Latest entry");
                Step($"{kind} B", "Instance 2");
                ui.Expect(string.IsNullOrEmpty(Input().Text), $"{kind} B reused A's draft");
                Step($"{kind} A", "Instance 1");
                Depth(2);
                ui.Expect(ReferenceEquals(original, Input()) && Input().Text == "54", $"{kind} A was recreated");
                break;
            case RecipeId.JoinResult:
                Step("Start both", "Choose a member");
                Depth(2);
                Step("Anna", "A · Anna");
                ui.Expect(Shows("B · Anna") && Shows("same result"), "Expected both callers to share one answer");
                IsRoot();
                break;
            case RecipeId.AccountSwitch:
                Step("Open document", "Company editor");
                Step("Switch to B", "Switch rejected");
                Depth(2);
                Toggle();
                Step("Switch to B", "Selected company B");
                IsRoot();
                break;
            case RecipeId.HiddenGuard:
                Step("Edit", "Contract #17");
                ui.Enter(Input(), "Draft 17");
                Step("Preview", "Draft 17");
                Step("Open contract #18", "hidden editor blocked");
                Depth(3);
                Toggle();
                Step("Open contract #18", "Previous contract history cleared");
                IsRoot();
                break;
            case RecipeId.QueueRetry:
                Step("Open ticket #41", "QueueFull");
                Step("Change selection", "Selected ticket #42");
                Step("Retry once", "Retry cancelled");
                Step("Change selection", "Selected ticket #41");
                Step("Retry once", "Access setup");
                Step("All tickets", "Open ticket #41");
                IsRoot();
                break;
            case RecipeId.AfterNavigation:
                var summary = section.CurrentPage;
                Step("Before replacement", "root is unchanged");
                ui.Expect(ReferenceEquals(summary, section.CurrentPage), "A failed factory replaced the root");
                Step("In NavigatedTo", "Report already open");
                var report = section.CurrentPage;
                ui.Expect(!ReferenceEquals(summary, report), "Arrival failure rolled back the report");
                Step("Retry loading", "126 orders");
                ui.Expect(ReferenceEquals(report, section.CurrentPage), "Retry recreated the report");
                IsRoot();
                break;
            case RecipeId.ResumeWizard:
                ui.Enter(Input(), "Maple Street");
                Step("Confirm", "Address · Maple Street");
                var payment = Input();
                ui.Enter(payment, "1234");
                Step("Simulate restart", "Address restored");
                ui.Expect(
                    Shows("Address · Maple Street") && !ReferenceEquals(payment, Input()) &&
                    string.IsNullOrEmpty(Input().Text),
                    "Payment must resume with the confirmed address and a new blank code field");
                Step("Start over", "Shipping address");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }
    }
}
