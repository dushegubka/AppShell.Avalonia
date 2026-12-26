namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.SampleApp.Examples;

internal static class ModalActions
{
    internal static void Verify(RecipeId id, DemoProbe ui)
    {
        switch (id)
        {
            case RecipeId.Confirm:
                ui.Click("Delete");
                ui.Click("Cancel");
                ExpectText("Draft · Business trip plan");
                ui.Click("Delete");
                ui.Click("Confirm");
                ExpectText("Draft deleted");
                ui.Click("Restore");
                ExpectText("Draft · Business trip plan");
                break;
            case RecipeId.Members:
                ui.Click("New project");
                ui.Enter(ui.All<TextBox>().First(), "Design sprint");
                ui.Click("Choose members");
                ui.Click(ui.All<CheckBox>().Single(box => box.Content as string == "Zoe"));
                ui.Click("Apply");
                ExpectText("Maria, Zoe");
                ui.Click("Create");
                ExpectText("Design sprint · Website update\nMaria, Zoe");
                break;
            case RecipeId.ChildDraft:
                ui.Click("Open waybill");
                ui.Click("Change address");
                ui.Click("Cancel");
                ExpectText("Markers × 6");
                ExpectText("12 Forest Street");
                ui.Click("Change address");
                ui.Click("7 Garden Street");
                ExpectText("Paper × 3");
                ui.Click("Save");
                ExpectText("7 Garden Street");
                break;
            case RecipeId.BusyDialog:
                ui.Click("Edit request");
                ui.Enter(ui.All<TextBox>().Single(), "Express delivery");
                ui.Click("Save");
                ui.Click("Close");
                ExpectText("Close blocked");
                ExpectText("Saved");
                ExpectText("Express delivery");
                break;
            case RecipeId.DiscardDialog:
                ui.Click("Edit address");
                ui.Enter(ui.All<TextBox>().Single(), "9 Oak Road");
                ui.Click("Close");
                ExpectText("Discard your address changes?");
                ui.Click("Cancel");
                ExpectText("Edits kept.");
                ui.Expect(ui.All<TextBox>().Single().Text == "9 Oak Road",
                    "Cancelling discard lost the edited address");
                ui.Click("Close");
                ExpectText("Discard your address changes?");
                ui.Click("Confirm");
                ExpectText("Changes discarded");
                ExpectText("7 Garden Street");
                break;
            case RecipeId.NestedChain:
                ui.Click("Open request");
                ui.Click("Supplier directory");
                ui.Click("New supplier");
                ui.Enter(ui.All<TextBox>().Single(), "Pacific");
                ui.Click("Add");
                ui.Wait(() => ui.All<ListBox>().Any(box => box.SelectedItem as string == "Pacific"),
                    "Supplier was not preselected");
                ui.Click("Select");
                ui.Click("Save");
                ExpectText("Pacific");
                break;
            case RecipeId.ModalQueue:
                ui.Click("Open waybill");
                ui.Click("Request printing");
                ui.Click("Request a copy");
                ExpectText("QueueFull");
                ui.Click("Close waybill");
                ExpectText("Print the waybill?");
                ui.Click("Confirm");
                ExpectText("Sent to printer");
                ui.Click("Send a copy manually");
                ui.Click("Confirm");
                ExpectText("Copy sent");
                break;
            case RecipeId.ParentVisible:
                ui.Click("Open invoice");
                ui.Click("Choose rate");
                ExpectText("Amount, ₽");
                ui.Click("20 %");
                ui.Click("Save");
                ExpectText("Rate 20%");
                break;
            case RecipeId.PresentationFallback:
                ui.Click("Choose address");
                ui.Click("Address book");
                ui.Click("7 Garden Street");
                ExpectText("UnsupportedPresentation");
                ui.Click("Save");
                ExpectText("7 Garden Street");
                break;
            case RecipeId.CancelWait:
                ui.Click("Open preview");
                ui.Click("Delete document");
                ui.Click("Close preview");
                ExpectText("Document deleted · Request cancelled");
                ui.Click("Open preview");
                ui.Click("Close preview");
                ui.Click("Confirm");
                ExpectText("Document sent");
                break;
            case RecipeId.OwnerDialog:
                ui.Click("Open order");
                WaitForOrderPreview();
                ui.Click("Remove order page");
                ExpectText("OwnerClosed");
                ui.Click("Open order");
                WaitForOrderPreview();
                ui.Click("Continue to approval");
                ExpectText("Approve order #312?");
                ui.Click("Confirm");
                ExpectText("Order #312 approved");
                break;
            case RecipeId.DependentLists:
                ui.Click("Choose location");
                var city = ui.All<ComboBox>().Single();
                city.SelectedIndex = 0;
                ui.Pump(40);
                city.SelectedIndex = 1;
                ui.Wait(() => ui.Has("22 Pushkin Street"), "Expected the second city's locations");
                ui.Expect(!ui.Has("10 Bauman Street"), "The first city replaced the new selection");
                ui.All<ListBox>().Single().SelectedIndex = 0;
                ui.Click("Select");
                ExpectText("Izhevsk · 22 Pushkin Street");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }

        void WaitForOrderPreview() =>
            ui.Wait(() => ui.All<Button>().Any(button => button.IsEffectivelyEnabled && button.Bounds.Width > 0 &&
                                                         button.GetVisualDescendants().OfType<TextBlock>().Any(label =>
                                                             label.Text == "Remove order page")),
                "The order preview did not open");

        void ExpectText(string text) =>
            ui.Wait(() => ui.Has(text), $"{id}: missing {text}");
    }
}
