namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::AppShell.Avalonia.SampleApp.Examples;
using global::Avalonia.Controls;

internal static class LifeActions
{
    internal static void Verify(RecipeId id, DemoProbe ui)
    {
        ui.Wait(() => ui.Has("Screen active"), "The main section did not activate.");
        switch (id)
        {
            case RecipeId.Debounce:
                Search(ui);
                break;
            case RecipeId.FirstLoad:
                ui.Wait(() => ui.Has("Furniture"), "Categories did not load.");
                RoundTrip(ui);
                ui.Expect(ui.Has("Furniture") && ui.Has("Catalog loads · 1"), "The catalog loaded twice.");
                break;
            case RecipeId.Polling:
                Poll(ui);
                break;
            case RecipeId.ThreeOperations:
                ui.Wait(() => ui.Has("Silver") && ui.Has("Gold per ounce") && ui.Has("$"),
                    "Missing instruments or quotes.");
                RoundTrip(ui);
                ui.Wait(() => ui.Has("Directory · Once · 1") && ui.Has("Details · WhileCurrent · 2") &&
                              ui.Has("Prices · WhileActive · 2"), "The three run counts must be 1, 2 and 2.");
                break;
            case RecipeId.SelectionRefresh:
                var products = ui.All<ComboBox>().Single();
                products.SelectedIndex = 1;
                ui.Wait(() => ui.Has("B · In stock  38"), "The new selection did not load.");
                ui.Pump(2100);
                ui.Expect(ui.Has("B · In stock  38") && ui.Has("Responses received · 1"), "A replaced B.");
                break;
            case RecipeId.RetryRequest:
                ui.Wait(() => ui.Has("Connection lost"), "Missing first failure.");
                var warehouse = ui.All<ComboBox>().Single();
                warehouse.SelectedIndex = 1;
                ui.Click("Retry");
                ui.Wait(() => ui.Has("2 250") && ui.Has("Attempts · 2"), "Retry did not load South.");
                ui.Expect(
                    warehouse.SelectedIndex == 1 && !ui.All<Button>().Any(button => Equals(button.Content, "Retry")),
                    "Retry lost the selection or remained visible.");
                break;
            case RecipeId.ManualRefresh:
                Feed(ui);
                break;
            case RecipeId.PauseModal:
                Modal(ui);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }
    }

    private static void RoundTrip(DemoProbe ui)
    {
        ui.Click("Open report");
        ui.Wait(() => ui.Has("Screen hidden") && !ui.Has("Screen active"), "The page remained active.");
        ui.Wait(() => ui.Button("Return").IsEffectivelyEnabled, "Report navigation did not finish.");
        ui.Click("Return");
        ui.Wait(() => ui.Has("Screen active") && ui.Button("Open report").IsEffectivelyEnabled,
            "The page did not reactivate.");
    }

    private static void Search(DemoProbe ui)
    {
        var entry = ui.All<TextBox>().Single();
        ui.Enter(entry, "k");
        ui.Enter(entry, "ka");
        ui.Wait(
            () => ui.All<TextBlock>()
                .Any(label => label.Text?.Contains("Kazan\nKaluga", StringComparison.Ordinal) == true),
            "Missing results for ka.");
        ui.Expect(Counter(ui, "Requests") == 1, "A partial query was sent.");
        ui.Enter(entry, "xyz");
        ui.Wait(() => ui.Has("No flights") && !ui.Has("Kazan"), "Stale results after an empty search.");
    }

    private static void Poll(DemoProbe ui)
    {
        ui.Wait(() => ui.Has("Machine 04"), "No initial reading.");
        ui.Pump(5100);
        ui.Expect(Counter(ui, "Sensor requests") > 1, "No periodic poll.");
        ui.Click("Open report");
        ui.Wait(() => ui.Has("Screen hidden"), "Polling page stayed active.");
        var requests = Counter(ui, "Sensor requests");
        ui.Pump(5100);
        ui.Expect(requests == Counter(ui, "Sensor requests"), "A hidden page made a request.");
        ui.Wait(() => ui.Button("Return").IsEffectivelyEnabled, "Report navigation did not finish.");
        ui.Click("Return");
        ui.Wait(() => ui.Has("Polling starts · 2") && Counter(ui, "Sensor requests") > requests,
            "Polling failed to resume.");
    }

    private static int Counter(DemoProbe ui, string label)
    {
        var text = ui.All<TextBlock>().Select(block => block.Text)
            .Single(value => value?.StartsWith(label + " · ", StringComparison.Ordinal) == true);
        return int.Parse(text!.Split(' ')[^1]);
    }

    private static void Feed(DemoProbe ui)
    {
        var toggle = ui.All<CheckBox>().Single();
        ui.Click(toggle);
        var count = Counter(ui, "Requests");
        RoundTrip(ui);
        ui.Pump(2200);
        ui.Expect(toggle.IsChecked == false && Counter(ui, "Requests") == count, "Disabled feed restarted.");
        ui.Click(toggle);
        ui.Wait(() => Counter(ui, "Requests") > count && ui.Has("Message №"), "Feed stayed paused.");
    }

    private static void Modal(DemoProbe ui)
    {
        string Price() => ui.All<TextBlock>().Single(block =>
            block.Text?.Contains("$  ·") == true && !block.Text.StartsWith("Buy at", StringComparison.Ordinal)).Text!;

        ui.Wait(() => ui.Has("$"), "No price arrived.");
        ui.Click("Place order");
        ui.Wait(() => ui.Has("Dialog open") && ui.Has("Buy at"), "Quote dialog missing.");
        var price = Price();
        ui.Pump(1200);
        ui.Expect(price == Price(), "The price changed behind the dialog.");
        ui.Click("Confirm");
        ui.Wait(() => ui.Has("Order placed") && ui.Has("Stream starts · 2") && Price() != price,
            "The order did not complete or the quote stream did not resume.");
    }
}
