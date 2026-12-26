namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::AppShell.Avalonia.SampleApp.Examples;
using global::AppShell.Avalonia.SampleApp.Examples.StateLabs;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal static class StateActions
{
    internal static void Verify(RecipeId id, DemoProbe ui)
    {
        if (id is RecipeId.FormConstructor or RecipeId.RestoreStacks or RecipeId.StateMismatch)
        {
            ui.Window.Width = 360;
            ui.Window.Height = 720;
            ui.Pump(40);
        }

        switch (id)
        {
            case RecipeId.View:
                ui.Enter(ui.All<TextBox>().Single(), "T-746");
                ui.Click("Verify number");
                ui.Wait(() =>
                    ui.All<LabReceiptView>().Any(view => view.DataContext is LabReceipt { Number: "T-746" }) &&
                    ui.Has("T-746"), "Generated template did not show the supplied serial number.");
                ui.Click("Back");
                ui.Wait(() => ui.All<TextBox>().Any(box => box.Text == "T-746"), "Lost the intake form on Back.");
                break;
            case RecipeId.Service:
                var team = ui.All<ComboBox>().Single();
                team.SelectedIndex = 1;
                var directory = SelectPerson(ui, "Maria Lukina");
                team.SelectedIndex = 0;
                var reopened = SelectPerson(ui, "Anna Levin");
                ui.Expect(!ReferenceEquals(directory, reopened), "A scoped directory survived form dismissal.");
                break;
            case RecipeId.FormConstructor:
                ui.Expect(ui.All<LabPeopleView>().Single().DataContext is not LabPeopleModel &&
                          ui.Has("parameterless constructor"), "The preview should use the parameterless constructor.");
                SelectPerson(ui, "Max Orlov");
                break;
            case RecipeId.AotCheck:
                ui.Click("Open page");
                ui.Wait(() => ui.All<LabNotePage>().Any() && ui.Has("LabNote"), "The generated page target failed.");
                ui.Click("Back");
                ui.Wait(() => ui.Has("Open form"), "Back did not return to the registration check.");
                SelectPerson(ui, "Anna Levin", "Open form");
                break;
            case RecipeId.PageScope:
                var first = OpenEditor(ui);
                ui.Click("Back");
                ui.Wait(() => first.Released && ui.Has($"Service #{first.Id} disposed"),
                    "Removing the editor must dispose its scoped service.");
                var next = OpenEditor(ui);
                ui.Expect(!ReferenceEquals(first, next), "Reopening the editor must create a distinct service.");
                break;
            case RecipeId.Restore:
            case RecipeId.RestoreStacks:
            case RecipeId.StateMismatch:
                Restore(ui, id);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }
    }

    private static StaffDirectory SelectPerson(DemoProbe ui, string person, string open = "Open form via DI")
    {
        ui.Click(open);
        ui.Wait(() => ui.Has(person), $"The staff directory did not load {person}.");
        var form = ui.All<LabPeopleView>().Select(view => view.DataContext).OfType<LabPeopleModel>().Single();
        ui.Expect(ui.Has($"StaffDirectory #{form.Directory.Id}"), "The DI constructor did not receive the service.");
        ui.Click(person);
        ui.Wait(() => ui.Has($"Selected · {person}") && ui.Button(open).IsEnabled,
            "The dialog result did not reach the caller.");
        return form.Directory;
    }

    private static EditorLease OpenEditor(DemoProbe ui)
    {
        ui.Click("Open editor");
        ui.Wait(() => ui.Has("MapWithPageScope"), "The scoped page factory did not run.");
        var editor = (ScopeEditor)ui.All<Shell>().Single().SelectedSection!.CurrentPage!.DataContext!;
        ui.Expect(!editor.Lease.Released && ui.Has($"MapWithPageScope · #{editor.Lease.Id}") &&
                  ui.Has("share a service"), "Factory and view model services differ.");
        return editor.Lease;
    }

    private static void Restore(DemoProbe ui, RecipeId id)
    {
        ui.Click("Open draft");
        Edit(ui, "Draft 706");
        if (id == RecipeId.RestoreStacks)
        {
            SwitchTab(ui, "Reader");
            ui.Wait(() => ui.Has("Open in region"), "Reader section did not activate.");
            ui.Click("Open in region");
            Edit(ui, "Second note 394");
        }

        ui.Click("Save");
        ui.Wait(() => ui.Has("Snapshot v2"), "The snapshot did not include the expected page stacks.");
        var original = ui.All<Shell>().Single().Session;
        Edit(ui, "Unsaved change");
        if (id == RecipeId.StateMismatch)
        {
            ui.Click("Try v1");
            ui.Wait(() => ui.Has("Version mismatch") && ui.Has("lab.note") && ui.Has("Open draft"),
                "Older state must be rejected before the first page opens.");
            ui.Expect(!ui.All<LabNotePage>().Any(), "An incompatible draft was displayed.");
        }

        ui.Click("Restore");
        ui.Wait(() => ui.Has("Snapshot restored"), "The fresh session failed to restore the saved draft.");
        ui.Expect(!ReferenceEquals(original, ui.All<Shell>().Single().Session), "Restore reused the original session.");
        if (id == RecipeId.RestoreStacks)
        {
            ui.Wait(() => ui.All<TextBox>().Any(box => box.Text == "Second note 394"),
                "The Reader region or active tab was lost.");
            SwitchTab(ui, "Notes");
        }

        ui.Wait(() => ui.All<TextBox>().Any(box => box.Text == "Draft 706"), "The original draft was not recovered.");
    }

    private static void SwitchTab(DemoProbe ui, string title)
    {
        var label = ui.All<TextBlock>().Single(block => block.Text == title);
        var point = label.TranslatePoint(new Point(label.Bounds.Width / 2, label.Bounds.Height / 2), ui.Window)
                    ?? throw new InvalidOperationException($"Tab {title} is detached.");
        ui.Window.MouseDown(point, MouseButton.Left);
        ui.Window.MouseUp(point, MouseButton.Left);
        ui.Pump();
    }

    private static void Edit(DemoProbe ui, string text)
    {
        ui.Wait(() => ui.All<TextBox>().Any(), "The draft editor was not shown.");
        var input = ui.All<TextBox>().Single();
        ui.Expect(input.Bounds is { Width: > 0, Height: > 0 }, "The editor is empty.");
        ui.Enter(input, text);
    }
}
