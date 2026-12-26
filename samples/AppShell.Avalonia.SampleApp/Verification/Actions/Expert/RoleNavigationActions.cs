namespace AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

internal static class RoleNavigationActions
{
    internal static void Verify(DemoProbe ui)
    {
        var shell = ui.Root.GetVisualDescendants().OfType<AppShell>().Single();
        ui.Wait(() => shell.SelectedSection?.Id == "overview" && shell.Items.Count == 1 && ui.Has("Public bulletin"),
            "The guest should start in the public section.");

        VerifyDenied(ui, shell);
        ui.Click("Become analyst");
        ui.Wait(() => shell.NavigationItems.Count == 3 && ui.Has("Role: Analyst"),
            "Granting the analyst role did not add Payroll and Audit.");

        ui.Click("Open /payroll/42");
        ui.Wait(() => shell.SelectedSection?.Id == "payroll" && ui.Has("Mira Chen") && ui.Has("3,200"),
            "An authorized link should open the actual payment in Payroll.");
        var restricted = shell.SelectedSection!;
        var payment = restricted.CurrentPage!;
        ui.Expect(restricted.StackDepth == 2 && payment.IsEffectivelyVisible, "Payment was not pushed.");

        ui.Click("Become guest");
        ui.Wait(() => shell.SelectedSection?.Id == "overview" && shell.Items.Count == 1 &&
                      shell.NavigationItems.Count == 1 && ui.Has("Role: Guest") && ui.Has("Public bulletin"),
            "Revocation must navigate home and remove both restricted sections.");
        ui.Expect(restricted.StackDepth <= 1 && !payment.IsAttachedToVisualTree() && !ui.Has("Mira Chen"),
            "Revocation left a private page attached or in the old stack.");
        ui.Click("Back");
        ui.Wait(() => ui.Has("No previous page") && shell.SelectedSection?.Id == "overview",
            "Back exposed a restricted page.");
        VerifyDenied(ui, shell);

        var originalWidth = ui.Window.Width;
        ui.Window.Width = 320;
        ui.Pump();
        ui.Click("Become analyst");
        ui.Wait(() => shell.Items.Count == 3, "Restoring the role did not restore the sections.");
        ui.Click("Open payroll");
        ui.Wait(() => shell.SelectedSection is { Id: "payroll", StackDepth: 1 } && ui.Has("Payment #42"),
            "Restoring access did not start at the Payroll root.");
        ui.Expect(!ReferenceEquals(restricted, shell.SelectedSection) && !ui.Has("Mira Chen"),
            "The previous private section was reused.");
        ui.Click("Payment #42");
        ui.Wait(() => ui.Has("Mira Chen"), "Opening a payment from its section failed.");
        ui.Click("Back");
        ui.Wait(() => shell.SelectedSection?.StackDepth == 1 && !ui.Has("Mira Chen"),
            "Back did not close the payment.");
        ui.Click("Become guest");
        ui.Wait(() => shell.Items.Count == 1 && shell.SelectedSection?.Id == "overview",
            "Revocation at the root failed.");
        ui.Click("Become analyst");
        ui.Click("Open audit");
        ui.Wait(() => shell.SelectedSection?.Id == "audit" && ui.Has("Review log"), "The Audit menu did not open.");
        ui.Click("Become guest");
        ui.Wait(() => shell.NavigationItems.Count == 1 && shell.SelectedSection?.Id == "overview" &&
                      !ui.Has("Review log"), "Revocation left Audit available.");
        VerifyDenied(ui, shell);
        ui.Window.Width = originalWidth;
        ui.Pump();
    }

    private static void VerifyDenied(DemoProbe ui, AppShell shell)
    {
        ui.Click("Open /payroll/42");
        ui.Wait(() => ui.Has("Link blocked") && ui.Has("Public bulletin"), "The deep link was not rejected.");
        ui.Expect(shell.SelectedSection is { Id: "overview", StackDepth: 1 } &&
                  !shell.NavigationItems.Any(item => item.Section.Id is "payroll" or "audit") &&
                  !ui.Has("Mira Chen"), "A guest can access payroll data.");
    }
}
