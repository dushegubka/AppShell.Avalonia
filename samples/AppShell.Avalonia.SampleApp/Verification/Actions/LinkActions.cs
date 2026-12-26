namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.SampleApp.Examples;
using global::AppShell.Avalonia.SampleApp.Examples.LinkLabs;

internal static class LinkActions
{
    internal static void Verify(RecipeId id, DemoProbe ui)
    {
        ui.Wait(() => ui.All<TextBlock>().Any(label => label.Text == "Instructions" && label.Bounds.Height > 0),
            "No visible instructions on the initial page.");
        switch (id)
        {
            case RecipeId.Route:
                Open(ui, "Product #42");
                ui.Click("Back");
                ui.Wait(() => Contains(ui, "Instructions") && !Contains(ui, "Product #42"),
                    "Back did not remove the product.");
                ui.Click("/products/abc");
                Open(ui, "InvalidParameters");
                ui.Expect(!Contains(ui, "Product #42"), "An invalid id opened a product.");
                break;
            case RecipeId.FormLink:
                ui.Click("Open");
                ui.Wait(() => ui.All<LabAddressView>().Any(), "Delivery form did not open.");
                var address = ui.All<TextBox>().Single(box => box.Text == "Market Street 42");
                ui.Enter(address, "Maple Avenue 10");
                ui.Click("Save");
                ui.Wait(() => Contains(ui, "Saved · Maple Avenue 10"), "Edited address was not returned.");
                ui.Click("Open");
                ui.Click("Cancel");
                ui.Wait(() => Contains(ui, "cancelled"), "Cancel did not dismiss the form.");
                ui.Expect(Contains(ui, "Saved · Maple Avenue 10"), "Cancelling replaced the saved address.");
                break;
            case RecipeId.NestedUrl:
                Open(ui, "Project 7");
                ui.Expect(Contains(ui, "Task #42"), "Wrong task in project 7.");
                ui.Click("/projects/8/tasks/42");
                Open(ui, "Project 8");
                ui.Expect(Contains(ui, "Task #42"), "Wrong task in project 8.");
                ui.Click("Back");
                ui.Wait(() => Contains(ui, "Project 7"), "Back did not restore the first task.");
                break;
            case RecipeId.UnknownLink:
                Open(ui, "NotFound");
                ui.Click("Stay");
                ui.Expect(!Contains(ui, "November sales"), "Stay unexpectedly navigated.");
                ui.Click("/reports/13");
                Open(ui, "Access denied");
                ui.Expect(!ui.All<Button>().Any(button => Equals(button.Content, "Go to reports")),
                    "Rejected link offered a fallback.");
                ui.Click("/archive/17");
                Open(ui, "NotFound");
                ui.Click("Go to reports");
                ui.Wait(() => Contains(ui, "November sales"), "The reports section did not open.");
                ui.Click("/reports/42");
                Open(ui, "Report #42");
                break;
            case RecipeId.RedirectLoop:
                Open(ui, "RedirectLoop");
                ui.Expect(!Contains(ui, "Sign in"), "Redirect loop opened a page.");
                ui.All<CheckBox>().Single(box => Equals(box.Content, "Allow /login")).IsChecked = true;
                ui.Pump();
                Open(ui, "Sign in");
                break;
            case RecipeId.ShareUri:
                var tab = ui.All<TextBox>().Single(box => box.Text == "payments");
                ui.Enter(tab, "..");
                ui.Wait(() => Contains(ui, "Invalid tab") && !Contains(ui, "/orders/42/payments"),
                    "Unsafe input kept the previous URI.");
                ui.Enter(tab, "due date");
                ui.Wait(() => Contains(ui, "/orders/42/due%20date"), "The generated URI did not escape the tab.");
                Open(ui, "Order #42");
                ui.Expect(ui.All<TextBlock>().Any(label => label.Text == "due date"), "Tab did not round-trip.");
                ui.Enter(tab, "");
                Open(ui, "Overview");
                break;
            case RecipeId.MultiFilter:
                Open(ui, "blue / large");
                ui.Expect(Contains(ui, "Tags (2)"), "The link lost repeated parameters.");
                ui.Click("/catalog?tag=light%20blue");
                Open(ui, "light blue");
                ui.Expect(Contains(ui, "Tags (1)"), "The decoded tag did not remain a single filter.");
                break;
            case RecipeId.LinkPreview:
                ui.Click("/missing/42");
                ui.Wait(() => Contains(ui, "No match"), "Stale preview after editing.");
                ui.Click("/orders/42");
                ui.Wait(() => Contains(ui, "Pattern") && Contains(ui, "Intercept · 0"),
                    "Preview performed a navigation.");
                ui.Expect(!Contains(ui, "Order #42"), "Preview opened the order.");
                Open(ui, "Order #42");
                ui.Expect(Contains(ui, "Intercept × 1"), "Opening did not check access once.");
                break;
            case RecipeId.ColdLink:
                ui.Click("Receive URI");
                ui.Expect(Contains(ui, "Buffered · /orders/42") && !Contains(ui, "Order #42"),
                    "First link was not buffered.");
                ui.Click("Receive URI");
                ui.Expect(Contains(ui, "Buffered · /orders/84"), "Second URI did not replace the first.");
                ui.Click("Start");
                ui.Wait(() => Contains(ui, "Order #84") && Contains(ui, "State restored"),
                    "Startup did not open the latest order.");
                ui.Click("Back");
                ui.Wait(() => Contains(ui, "Instructions") && !Contains(ui, "Order #84"),
                    "Back did not return to the restored page.");
                ui.Expect(!Contains(ui, "Order #42"), "Startup replayed two links.");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }
    }

    private static bool Contains(DemoProbe ui, string text) =>
        ui.Root.GetVisualDescendants().Where(control => control.IsEffectivelyVisible).Any(control => control switch
        {
            TextBlock label => label.Text?.Contains(text, StringComparison.OrdinalIgnoreCase) == true,
            TextBox box => box.Text?.Contains(text, StringComparison.OrdinalIgnoreCase) == true,
            _ => false
        });

    private static void Open(DemoProbe ui, string expected)
    {
        var open = ui.Button("Open");
        ui.Click(open);
        ui.Wait(() => open.IsEffectivelyEnabled && Contains(ui, expected), $"Missing link result '{expected}'.");
    }
}
