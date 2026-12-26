namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::AppShell.Avalonia.SampleApp.Examples.Expert.FeatureModules;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal static class FeatureModulesActions
{
    internal static void Verify(DemoProbe ui)
    {
        StockItem CurrentItem() =>
            ui.All<ContentPage>().Select(page => page.DataContext).OfType<StockItem>().Single();

        var shell = ui.Root.GetVisualDescendants().OfType<Shell>().Single();
        ui.Wait(() => shell.SelectedSection?.Id == "orders" && ui.Has("Open order"), "Orders did not load");
        ui.Click("Open order");
        ui.Wait(() => ui.Has("Order #481"), "Order view was not created");
        var order = ui.All<TextBlock>().Single(block => block.Text == "Order #481");
        ui.Click("Load stock");
        ui.Wait(() => shell.SelectedSection?.Id == "stock" && ui.Has("Open item"), "Stock section missing");
        var original = shell.SelectedSection;
        ui.Click("Open item");
        ui.Wait(() => ui.Has("On hand: 12"), "Item view was not created");
        var originalItem = CurrentItem();
        ui.Click("Receive 5");
        ui.Wait(() => ui.Has("On hand: 17"), "Receiving did not update the stock item");
        ui.Click("Orders");
        ui.Wait(
            () => shell.SelectedSection?.Id == "orders" && order.IsEffectivelyVisible && order.IsAttachedToVisualTree(),
            "Opening Stock replaced the active order");
        ui.Click("Stock");
        ui.Wait(() => ui.Has("On hand: 17"), "Stock lost its own region");
        ui.Click("Back to stock");
        ui.Wait(() => ui.Has("Open item"), "Back did not show the current catalog");
        ui.Click("Open item");
        ui.Wait(() => ui.Has("On hand: 17"), "Going back reset the module's inventory");
        ui.Expect(ReferenceEquals(originalItem, CurrentItem()), "Back created a second copy of the stock item");
        ui.Click("Unload stock");
        ui.Click("Cancel");
        ui.Expect(shell.Items.Count == 2 && ui.Has("On hand: 17"), "Cancel unexpectedly removed Stock");
        ui.Click("Unload stock");
        ui.Click("Unload");
        ui.Wait(() => shell.Items.Count == 1 && shell.SelectedSection?.Id == "orders" && ui.Has("Order #481"),
            "Unload did not return to the original order");
        var width = ui.Window.Width;
        ui.Window.Width = 320;
        ui.Pump();
        ui.Click("Load stock");
        ui.Wait(() => shell.SelectedSection?.Id == "stock" && shell.SelectedSection != original,
            "The original stock section was reused");
        ui.Click("Open item");
        ui.Wait(() => ui.Has("On hand: 12"), "Reload restored a disposed view model");
        ui.Expect(!ReferenceEquals(originalItem, CurrentItem()), "Reload retained the old module's model");
        ui.Click("Back to stock");
        ui.Wait(() => ui.Has("Open item"), "Back did not restore the stock root");
        ui.Window.Width = width;
        ui.Pump();
    }
}
