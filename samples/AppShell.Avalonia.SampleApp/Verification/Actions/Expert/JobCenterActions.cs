namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays.Hosting;

internal static class JobCenterActions
{
    internal static void Verify(DemoProbe ui)
    {
        var host = ui.Root.GetVisualDescendants().OfType<AppShellOverlayHost>().Single();
        ui.Expect(ui.Has("24 products") && host.Toasts.Count == 0, "The local inventory is missing.");

        void Start()
        {
            ui.Click("Start both");
            ui.Wait(
                () => host.Toasts.Count == 2 &&
                      host.Toasts.All(toast => toast.HasProgress && toast.Progress is > 0 and < 1),
                "Expected two concurrent progress notifications.");
            ui.Expect(!ui.Button("Start both").IsEffectivelyEnabled, "An active batch cannot start twice.");
        }

        void OpenReport(int attempts)
        {
            ui.Wait(() => host.Toasts.Count == 1 && ui.Has("Open results"), "The completion toast did not appear.");
            var action = host.GetVisualDescendants().OfType<Button>()
                .Single(button => Equals(button.Content, "Open results"));
            ui.Click(action);
            ui.Wait(() => ui.Has("Inventory report") && ui.Has("192 units") && ui.Has("7 products"),
                "Inventory totals on the results page are wrong.");
            ui.Expect(ui.Has($"Check attempts • {attempts}") && ui.Has("#07 (0)"),
                "The report lost the retry count or the empty product.");
            ui.Click("Back to jobs");
            ui.Wait(() => host.Toasts.Count == 0 && ui.All<Button>()
                    .Any(button => Equals(button.Content, "Start both") && button.IsEffectivelyEnabled),
                "Job center did not reset.");
        }

        Start();
        var total = host.Toasts.Single(toast =>
            toast.Content is string title && title.StartsWith("Count units", StringComparison.Ordinal));
        var progress = total.Progress;
        ui.Click("Cancel check");
        ui.Wait(() => host.Toasts.Count == 1 && ui.Has("Check cancelled"),
            "Cancellation did not close the stock check.");
        ui.Wait(() => total.Progress > progress && ReferenceEquals(host.Toasts.Single(), total),
            "Cancelling the check interrupted the unit count.");
        ui.Click("Retry check");
        ui.Wait(() => host.Toasts.Count == 2 && ui.Has("Attempt 2"), "The cancelled check was not retried.");
        OpenReport(2);

        ui.Window.Width = 320;
        ui.Pump(60);
        ui.Expect(host.Bounds.Width is > 0 and <= 320, "The job center is wider than a phone.");
        Start();
        OpenReport(1);
    }
}
