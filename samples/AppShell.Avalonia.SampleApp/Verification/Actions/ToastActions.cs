namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Headless;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.SampleApp.Examples;

internal static class ToastActions
{
    internal static void Verify(RecipeId id, DemoProbe ui)
    {
        if (id is RecipeId.ToastOwners or RecipeId.ToastInput or RecipeId.UndoDelete or RecipeId.ToastPoint
            or RecipeId.ToastOverload or RecipeId.ToastHover or RecipeId.JobKeys)
        {
            ui.Window.Width = 390;
            ui.Pump(60);
        }

        var host = ui.Root.GetVisualDescendants().OfType<AppShellOverlayHost>().Single();
        ui.Expect(host.Bounds is { Width: > 0, Height: > 0 }, "Empty toast host");
        ui.Expect(ui.Has("Visible notifications • 0 of"),
            "Expected the live notification counter before the first action");
        ui.Expect(ui.Root.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible)
            .All(button => button.Bounds.Width <= host.Bounds.Width + 2), "Action clipped at narrow width");

        void ExpectToast(string text)
        {
            ui.Wait(() => host.Toasts.Any(item => Equals(item.Content, text)) &&
                          host.GetVisualDescendants().OfType<TextBlock>().Any(label =>
                              label.IsEffectivelyVisible && label.Bounds.Width > 0 && label.Text == text),
                $"Expected a rendered toast: {text}");
            ui.Expect(ui.Has($"Visible notifications • {host.Toasts.Count} of"), "Stale notification count");
        }

        void ExpectStatus(string text) => ui.Wait(() => ui.Has(text), $"Missing result: {text}");

        switch (id)
        {
            case RecipeId.Scope:
            case RecipeId.ToastOwners:
                ui.Click("Open draft");
                ExpectToast(id == RecipeId.Scope ? "Unsaved changes" : "Select a line");
                if (id == RecipeId.ToastOwners)
                {
                    ExpectToast("Backup complete");
                }

                ui.Click("Close document");
                ExpectStatus("OwnerClosed");
                ui.Wait(() => host.Toasts.Count == (id == RecipeId.Scope ? 0 : 1), "page dismissal");
                if (id == RecipeId.ToastOwners)
                {
                    ExpectToast("Backup complete");
                }

                break;
            case RecipeId.Progress:
                ui.Click("Start export");
                ui.Wait(() => host.Toasts is [{ HasProgress: true, Progress: > 0 and < 1 }], "visible progress");
                var running = host.Toasts.Single();
                ExpectToast("Export complete");
                ui.Expect(host.Toasts is [{ HasProgress: false }] && ReferenceEquals(host.Toasts[0], running),
                    "in-place completion");
                ExpectStatus("100%");
                break;
            case RecipeId.JobKeys:
                ui.Click("Start both");
                ExpectToast("Sales");
                ExpectToast("Stock");
                ui.Click("Sales 40%");
                ui.Wait(() => host.Toasts.Any(item => item.Progress == 0.4), "sales progress");
                host.Toasts.Single(item => item.Progress == 0.4).DismissCommand.Execute(null);
                ui.Click("Stock 70%");
                ui.Wait(() => host.Toasts is [{ Progress: 0.7 }], "stock progress only");
                ui.Click("Sales 40%");
                ExpectStatus("no active toast");
                break;
            case RecipeId.Policy:
                ui.Click("Check channels");
                ExpectStatus("DismissedByPolicy");
                ExpectToast("Saved • 3 s");
                ExpectToast("Review requested • 12 s");
                ui.Expect(host.Toasts.Count == 2, "filtered channel");
                break;
            case RecipeId.Position:
                ui.Click("Show both");
                ExpectToast("Queued");
                ExpectToast("Synced");
                ui.Expect(host.ToastStackPosition == new Point(24, 72), "initial stack origin");
                ui.Click("Move stack");
                ui.Expect(
                    host.ToastStackPosition is null && host.PositionedToasts is [{ ToastPosition: { X: 24, Y: 180 } }],
                    "fixed hint");
                break;
            case RecipeId.ToastPoint:
                ui.Click("Measure");
                ExpectToast("120 DIP");
                ui.Expect(host.PositionedToasts is [{ ToastPosition: { X: 144, Y: 96 } }], "measured endpoint");
                ui.Click("Save");
                ExpectToast("Saved");
                ui.Expect(host.CornerToasts.Count == 1 && host.PositionedToasts.Count == 1, "two placement modes");
                break;
            case RecipeId.ToastHover:
                ui.Click("With pause");
                ExpectToast("Reports / November / Sales.csv");
                var toast = host.GetVisualDescendants().OfType<ContentPresenter>()
                    .Single(p => p.Content is OverlayPresentation);
                ui.Window.MouseMove(toast.TranslatePoint(new Point(toast.Bounds.Width / 2, toast.Bounds.Height / 2),
                    ui.Window)!.Value);
                ui.Wait(() => toast.IsPointerOver && host.PauseToastsOnHover, "hover over toast");
                ui.Pump(4200);
                ui.Expect(host.Toasts.Count == 1, "The hovered toast should outlive its four-second timeout");
                ui.Window.MouseMove(default);
                host.Toasts.Single().DismissCommand.Execute(null);
                ui.Wait(() => host.Toasts.Count == 0, "dismiss file");
                ui.Click("Without pause");
                ExpectToast("Reports / November / Sales.csv");
                ui.Expect(!host.PauseToastsOnHover, "unpaused timer");
                ui.Wait(() => host.Toasts.Count == 0, "Timer without pause did not expire");
                break;
            case RecipeId.ToastOverload:
                ui.Click("Fill slot");
                ExpectToast("Syncing…");
                ui.Click("Report error");
                ExpectStatus("(QueueFull) • 1");
                ExpectStatus("File #1 failed to upload");
                ui.Expect(host.Toasts.Count == 1, "single slot");
                break;
            case RecipeId.UndoDelete:
                ui.Click("Delete “Budget”");
                ui.Click("Delete “Plan”");
                ui.Wait(() => host.Toasts.Count == 2, "two undo actions");
                var plan = host.Toasts.Select(item => (Control)item.Content).Single(content =>
                    content.GetVisualDescendants().OfType<TextBlock>()
                        .Any(label => label.Text == "“Plan” moved to trash"));
                ui.Click(plan.GetVisualDescendants().OfType<Button>()
                    .Single(button => Equals(button.Content, "Restore")));
                ExpectStatus("In trash • Budget");
                ui.Wait(() => host.Toasts.Count == 1, "restore second document");
                break;
            case RecipeId.ToastInput:
                ui.Click("Reply");
                ui.Click("Switch chat");
                ExpectStatus("Active chat • Denis");
                ExpectStatus("Recipient • Anna");
                var field = host.GetVisualDescendants().OfType<TextBox>().Single();
                ui.Enter(field, "   Hello   ");
                ui.Click("Send");
                ExpectStatus("Sent to Anna • Hello");
                break;
            case RecipeId.ToastDuration:
                ui.Click("Show conflict");
                ui.Click("Save");
                ExpectToast("Version conflict • 12 s");
                ExpectToast("Saved • 3 s");
                ui.Wait(() => host.Toasts.Count == 1, "shorter timer");
                ExpectToast("Version conflict • 12 s");
                break;
            case RecipeId.PolicyDuration:
                ui.Click("Compare timers");
                ExpectToast("Saved • 3 s");
                ExpectToast("Review • 12 s");
                ui.Wait(() => host.Toasts.Count == 1, "default timer");
                ExpectToast("Review • 12 s");
                ui.Click("Override to 5 s");
                ExpectToast("Review • 5 s");
                ui.Expect(host.Toasts.Count == 1, "override timer");
                break;
            case RecipeId.ToastPriority:
                ui.Click("Start queue");
                ExpectStatus("Accept edits?");
                ui.Click("Accept");
                ExpectToast("2 • New version");
                ui.Wait(() => host.Toasts is [{ Content: "1 • First version" }], "first version after second");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }
    }
}
