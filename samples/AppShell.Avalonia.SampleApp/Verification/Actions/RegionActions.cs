namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.SampleApp.Examples;

internal static class RegionActions
{
    internal static void Verify(RecipeId id, DemoProbe ui)
    {
        switch (id)
        {
            case RecipeId.Split:
                var list = One<ListBox>(ui);
                ui.Wait(() => ui.Has("Desk lamp"), "The first order has no details.");
                SelectRow(ui, list, 1);
                ui.Wait(() => ui.Has("Tea set") && ui.Has("Ilya"), "Order 372 was not shown.");
                ui.Click("Hide list");
                ui.Expect(!One<SplitView>(ui).IsPaneOpen && ui.Has("Tea set"), "Hiding the pane also hid the order.");
                ui.Click("Show list");
                ui.Expect(list.SelectedIndex == 1 && ui.Has("Back history is empty"),
                    "Changing rows lost the selection or added history.");
                break;
            case RecipeId.Mail:
                ui.Wait(() => ui.Has("Departure on Saturday"), "The mail reader did not open the first message.");
                ui.Click("Open attachment");
                ui.Wait(() => ui.Has("09:20"), "Trip attachment missing.");
                ui.Click("B");
                ui.Wait(() => ui.Has("review the plan") && !ui.Has("09:20"),
                    "Message B did not replace the attachment.");
                var readerBack = ui.Button("Back");
                ui.Click(readerBack);
                ui.Wait(() => ui.Has("Choose a message"), "Back did not clear the reader.");
                ui.Expect(!readerBack.IsEnabled, "Back should be disabled on an empty stack.");
                ui.Expect(!ui.Has("Departure on Saturday"), "Message A remained in the reader.");
                ui.Expect(!ui.Has("review the plan"), "Message B remained in the reader.");
                break;
            case RecipeId.LatestSelection:
                ui.Click("A");
                ui.Click("B");
                ui.Click("C");
                ui.Wait(() => ui.Has("Our seats are in the first row") && ui.Has("cancelled: 2"),
                    "The last request must win and cancel two pending loads.");
                ui.Click("Open attachment");
                ui.Wait(() => ui.Has("01 · 02"), "Tickets attachment missing.");
                break;
            case RecipeId.TwoRegions:
                ui.Wait(() => ui.Has("15 days") && ui.Has("30 days"), "The two versions were not loaded.");
                ui.Click("Attachment");
                ui.Wait(() => ui.Has("Estimate") && ui.Has("30 days"), "The left attachment changed the right pane.");
                ui.Click("Attachment");
                ui.Wait(() => ui.Has("Estimate") && ui.Has("Quote"), "Both panes should show attachments.");
                ui.Click(ui.All<Button>().Last(button => button.Content is TextBlock { Text: "Back" }));
                ui.Wait(() => ui.Has("Estimate") && ui.Has("30 days"),
                    "Right Back did not preserve the left attachment.");
                break;
            case RecipeId.BackRegion:
                ui.Wait(() => ui.Has("Estimate") && ui.Has("Quote"), "Missing starting attachments.");
                ui.Click("Right");
                ui.Click("Load in background on the left");
                ui.Wait(() => ui.Has("Approved"), "The left background page failed to load.");
                ui.Click("Back in active pane");
                ui.Wait(() => ui.Has("Approved") && ui.Has("30 days"), "Background load stole active Back.");
                ui.Click("Left");
                ui.Click("Back in active pane");
                ui.Wait(() => ui.Has("Estimate") && ui.Has("30 days"), "Left Back did not restore the estimate.");
                break;
            case RecipeId.SelectionRollback:
                VerifyInvoice(ui);
                break;
            case RecipeId.EditConflict:
                VerifyAddress(ui);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }
    }

    private static void VerifyInvoice(DemoProbe ui)
    {
        ui.Wait(() => ui.Has("Deposit"), "The initial invoice editor is empty.");
        var list = One<ListBox>(ui);
        ui.Enter(One<TextBox>(ui), "Draft A");
        SelectRow(ui, list, 1);
        ui.Wait(() => ui.Has("Discard edits"), "No leave request for invoice A.");
        ui.Click("Cancel");
        ui.Wait(() => list.SelectedIndex == 0 && list.IsEnabled && ui.Has("Draft A"),
            "Cancelling lost the draft or the row highlight.");
        SelectRow(ui, list, 1);
        ui.Wait(() => ui.Has("Discard edits"), "Second switch did not ask for a decision.");
        ui.Click("OK");
        ui.Wait(() => list.SelectedIndex == 1 && list.IsEnabled && ui.Has("Services"),
            "Accepted switch did not show invoice B.");
        ui.Enter(One<TextBox>(ui), "Paid");
        ui.Click("Save");
        SelectRow(ui, list, 2);
        ui.Wait(() => ui.Has("Delivery") && list.IsEnabled, "Saved invoice still blocked leaving.");
        SelectRow(ui, list, 1);
        ui.Wait(() => ui.Has("Paid"), "Saved invoice lost its memo.");
    }

    private static void VerifyAddress(DemoProbe ui)
    {
        var field = One<TextBox>(ui);
        ui.Enter(field, "21 Main Street");
        ui.Click("Edit as colleague");
        ui.Wait(() => ui.Has("12 Garden St"), "Colleague edit missing.");
        ui.Click(One<CheckBox>(ui));
        ui.Click("Save");
        ui.Wait(() => ui.Has("Overwrite the server"), "The conflict did not open a comparison.");
        ui.Click("OK");
        ui.Wait(() => ui.Has("changed again") && ui.Has("13 Garden St") && field.Text == "21 Main Street",
            "A later edit was overwritten or the draft was lost.");
        ui.Click("Save");
        ui.Wait(() => ui.Has("Overwrite the server"), "Conflict retry did not compare the latest versions.");
        ui.Click("OK");
        ui.Wait(() => ui.Has("Saved revision 4"), "The accepted retry did not save revision 4.");
        ui.Click("Edit as colleague");
        ui.Click("Save");
        ui.Wait(() => ui.Has("Overwrite the server"), "Expected a new conflict.");
        ui.Click("Cancel");
        ui.Wait(() => field.Text == "15 Garden St" && ui.Has("Loaded the latest address"),
            "Cancel did not load the server version.");
    }

    private static void SelectRow(DemoProbe ui, ListBox list, int index)
    {
        var row = list.ContainerFromIndex(index) as ListBoxItem ??
                  throw new InvalidOperationException($"Missing row {index}.");
        row.BringIntoView();
        ui.Pump();
        var center = new Point(row.Bounds.Width / 2, row.Bounds.Height / 2);
        var point = row.TranslatePoint(center, ui.Window) ?? throw new InvalidOperationException("Row is detached.");
        ui.Window.MouseDown(point, MouseButton.Left);
        ui.Window.MouseUp(point, MouseButton.Left);
        ui.Pump();
    }

    private static T One<T>(DemoProbe ui) where T : Control =>
        ui.Root.GetVisualDescendants().OfType<T>().Single(item => item.IsEffectivelyVisible);
}
