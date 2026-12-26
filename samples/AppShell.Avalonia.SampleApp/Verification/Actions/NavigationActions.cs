namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.SampleApp.Examples;

internal static class NavigationActions
{
    internal static void Verify(RecipeId id, DemoProbe ui)
    {
        switch (id)
        {
            case RecipeId.Minimal: Minimal(ui); break;
            case RecipeId.Fullscreen: Fullscreen(ui); break;
            case RecipeId.Lazy: Lazy(ui); break;
            case RecipeId.SectionReturn: Return(ui); break;
            case RecipeId.SectionStacks: Stacks(ui); break;
            case RecipeId.Guard: Guard(ui); break;
            case RecipeId.AutosaveBack: Autosave(ui); break;
            case RecipeId.LeaveCheck: LeaveCheck(ui); break;
            case RecipeId.Selection: Selection(ui); break;
            case RecipeId.Forward: History(ui, false); break;
            case RecipeId.ForwardBranch: History(ui, true); break;
            case RecipeId.Picker: Picker(ui); break;
            case RecipeId.TypedRange: Range(ui); break;
            case RecipeId.Double: DoubleTap(ui); break;
            case RecipeId.Telemetry: Telemetry(ui); break;
            default: throw new ArgumentOutOfRangeException(nameof(id));
        }
    }

    private static void Expect(DemoProbe ui, string message) =>
        ui.Wait(() => ui.Has(message), $"Missing visible text: {message}");

    private static T See<T>(DemoProbe ui) where T : Control
    {
        ui.Wait(() => ui.All<T>().Any(), $"No visible {typeof(T).Name}.");
        return ui.All<T>().First();
    }

    private static void ClickSection(DemoProbe ui, string label)
    {
        var tab = ui.All<TextBlock>().First(item => item.Text == label);
        var point = tab.TranslatePoint(new Point(tab.Bounds.Width / 2, tab.Bounds.Height / 2), ui.Window)
                    ?? throw new InvalidOperationException($"Missing position for {label}");
        ui.Window.MouseDown(point, MouseButton.Left);
        ui.Window.MouseUp(point, MouseButton.Left);
        ui.Pump();
    }

    private static void Minimal(DemoProbe ui)
    {
        ui.Click("Open order #42");
        Expect(ui, "Pickup · 3 items · ₽4,800");
        ClickSection(ui, "Settings");
        See<CheckBox>(ui);
        ClickSection(ui, "Orders");
        Expect(ui, "Pickup · 3 items · ₽4,800");
        ui.Click("Back");
        Expect(ui, "Open order #42");
    }

    private static void Fullscreen(DemoProbe ui)
    {
        ui.Click("Open without menu");
        Expect(ui, "Kitchen · 18 m²");
        ui.Expect(!See<AppShell>(ui).IsNavigationEffectivelyVisible, "Unexpected navigation state.");
        ui.Click("Back");
        Expect(ui, "Open without menu");
        ui.Expect(See<AppShell>(ui).IsNavigationEffectivelyVisible, "Unexpected navigation state.");
    }

    private static void Lazy(DemoProbe ui)
    {
        Expect(ui, "Report loads · 0");
        ClickSection(ui, "Reports");
        Expect(ui, "November · 148 orders");
        Expect(ui, "Report loads · 1");
        ClickSection(ui, "Overview");
        Expect(ui, "Select Reports to load");
        ClickSection(ui, "Reports");
        Expect(ui, "November · 148 orders");
        Expect(ui, "Report loads · 1");
    }

    private static void Guard(DemoProbe ui)
    {
        ui.Click("Open editor");
        ui.Enter(See<TextBox>(ui), "Project review");
        ui.Click("Back");
        ui.Click("Stay");
        ui.Wait(() => !ui.Has("Leave without saving?"), "The leave prompt did not close.");
        ui.Pump();
        ui.Wait(() => See<TextBox>(ui).IsEffectivelyEnabled, "Editor stayed locked.");
        ui.Expect(See<TextBox>(ui).Text == "Project review", "Unexpected navigation state.");
        ui.Click("Back");
        Expect(ui, "Leave without saving?");
        ui.Click("Leave");
        Expect(ui, "Open editor");
        Expect(ui, "Review mockups");
    }

    private static void Selection(DemoProbe ui)
    {
        ui.Click("Open folder");
        var files = See<ListBox>(ui);
        ui.Expect(files.SelectedIndex >= 0, "The folder should start with a selected file.");
        ui.Click("Back");
        ui.Wait(() => files.SelectedIndex == -1, "Expected selection or navigation state was not reached.");
        ui.Expect(files.IsEffectivelyVisible, "Back should first clear selection without closing the folder.");
        ui.Click("Back");
        Expect(ui, "Open folder");
    }

    private static void History(DemoProbe ui, bool branch)
    {
        ui.Expect(!ui.Button("Forward").IsEffectivelyEnabled, "Forward must start disabled.");
        ui.Click("Open article");
        Expect(ui, "Article instance · 1");
        ui.Click("Back");
        ui.Wait(() => ui.All<Button>().Any(button => Equals(button.Content, "Forward") && button.IsEffectivelyEnabled),
            "Forward remained disabled after Back.");
        ui.Click(branch ? "Another article" : "Forward");
        Expect(ui, "Article instance · 2");
        if (branch)
        {
            Expect(ui, "Evening by the sea");
            ui.Expect(!See<AppShell>(ui).ShellNavigation.CanGoForward, "New branch must discard Forward.");
        }
    }

    private static void DoubleTap(DemoProbe ui)
    {
        ui.Click("Double tap");
        Expect(ui, "Requests · 2   Cards created · 1");
        ui.Click("Back");
        Expect(ui, "Double tap");
    }

    private static void Telemetry(DemoProbe ui)
    {
        ui.Click("Open product");
        ui.Click("Specifications");
        Expect(ui, "Oak · 6 kg");
        Expect(ui, "Recorded visits · 2");
    }

    private static void Picker(DemoProbe ui)
    {
        ui.Click("Choose date");
        var picker = See<DatePicker>(ui);
        var next = picker.SelectedDate!.Value.AddDays(1);
        picker.SelectedDate = next;
        ui.Click("Apply");
        Expect(ui, $"Check-in · {next:dd.MM.yyyy}");
        ui.Click("Choose date");
        See<DatePicker>(ui).SelectedDate = next.AddDays(1);
        ui.Click("Back");
        Expect(ui, $"Check-in · {next:dd.MM.yyyy}");
    }

    private static void Return(DemoProbe ui)
    {
        ui.Enter(See<TextBox>(ui), "Request 45");
        ui.Click("Set up signature");
        ui.Wait(() => See<TextBox>(ui).Text == "Anna Petrova",
            "Expected selection or navigation state was not reached.");
        ui.Click("Back");
        See<CheckBox>(ui);
        ui.Click("Back");
        ui.Wait(() => See<TextBox>(ui).Text == "Request 45", "Expected selection or navigation state was not reached.");
    }

    private static void Stacks(DemoProbe ui)
    {
        ui.Click("Open message");
        Expect(ui, "The mockups are ready for review.");
        ui.Click("Go to settings");
        Expect(ui, "Open Notifications and change the checkbox.");
        ui.Click("Notifications");
        See<CheckBox>(ui).IsChecked = false;
        ui.Click("Back to message");
        Expect(ui, "The mockups are ready for review.");
        ui.Click("Go to settings");
        ui.Expect(See<CheckBox>(ui).IsChecked == false, "Settings lost its unchecked notification preference.");
    }

    private static void LeaveCheck(DemoProbe ui)
    {
        ui.Click("Open shift");
        ui.Click("Back");
        Expect(ui, "Some transactions are still open.");
        See<CheckBox>(ui).IsChecked = true;
        ui.Click("Back");
        Expect(ui, "The server approved the request.");
        Expect(ui, "Open shift");
    }

    private static void Range(DemoProbe ui)
    {
        ui.Click("Change period");
        var start = See<DatePicker>(ui);
        var end = ui.All<DatePicker>().Last();
        var original = start.SelectedDate!.Value;
        end.SelectedDate = original.AddDays(-1);
        ui.Expect(!ui.Button("Apply").IsEffectivelyEnabled, "An invalid range must disable Apply.");
        Expect(ui, "The end date precedes the start date.");
        end.SelectedDate = original.AddDays(2);
        See<ComboBox>(ui).SelectedIndex = 0;
        ui.Click("Apply");
        Expect(ui, $"{original:dd.MM.yyyy} — {original.AddDays(2):dd.MM.yyyy} · UTC");
    }

    private static void Autosave(DemoProbe ui)
    {
        ui.Click("Open editor");
        ui.Enter(See<TextBox>(ui), "Revised text");
        ui.Click("Autosave");
        ui.Click("Back");
        Expect(ui, "Open editor");
        Expect(ui, "Revised text");
        Expect(ui, "Saved · writes 1");
    }
}
