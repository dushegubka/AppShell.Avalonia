namespace AppShell.Avalonia.SampleApp.Verification;

using global::AppShell.Avalonia.SampleApp.Localization;
using global::AppShell.Avalonia.SampleApp.Verification.Actions;
using global::AppShell.Avalonia.SampleApp.Views;
using global::AppShell.Avalonia.SampleApp.Views.Catalog;
using global::AppShell.Avalonia.SampleApp.Views.Showcase;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;

internal static class ShowcaseVerification
{
    internal static void Run()
    {
        var language = Strings.English;
        Strings.English = true;
        var catalog = new CatalogView();
        var window = new Window { Width = 1280, Height = 820, Content = catalog };
        try
        {
            window.Show();
            var ui = new DemoProbe(window, catalog);
            ui.Pump();
            catalog.Shell.SelectedItem = catalog.Showcase;
            ui.Wait(() => ui.All<MailReader>().Any(), "Mail did not open on desktop");
            ui.Click("Plan.pdf");
            ui.Wait(() => ui.Has("Task planning"), "Attachment did not open");
            ui.Click("Back to message");
            ui.Wait(() => ui.Has("Reply"), "Reader did not return");
            ui.Click("Reply");
            ui.Wait(() => ui.Has("Send"), "Reply did not open");
            ui.Enter(ui.All<TextBox>().Single(box => box.AcceptsReturn), "Thanks");
            ui.Click("Send");
            ui.Wait(() => ui.Has("Reply sent") && ui.Has("Thanks"), "Reply did not reach the thread");
            ui.Click("Project meeting");
            ui.Wait(() => ui.Has("Max Orlov") && !ui.Has("Thanks"), "Reply leaked into another thread");
            ui.Click("Plans for the week");
            ui.Wait(() => ui.Has("Thanks"), "Reopening mail lost the reply");

            void Switch(string name, string action, string result)
            {
                ui.Click("Choose demo");
                ui.Click(name);
                ui.Wait(() => ui.Has(action), $"Missing initial content: {name}");
                ui.Click(action);
                ui.Wait(() => ui.Has(result), $"No result from {name}: {action}");
            }

            Switch("Sign up", "Start", "Your name");
            Switch("Document window", "Cost breakdown", "Equipment");
            Switch("Four edges", "Search", "Flight search");
            ui.Click("Close");
            Switch("Toast priority", "Start queue", "Accept edits?");
            ui.Click("Accept");
            Switch("Two regions", "Attachment", "Estimate");
            Switch("Section tree", "Select by ID · sales", "248");
            Switch("Adaptive address", "Edit address", "Save");
            ui.Enter(ui.All<TextBox>().Single(box => box.IsEffectivelyVisible), "North");
            ui.Click("Save");
            ui.Wait(() => ui.Has("North"), "Address was not saved");
            ui.Click("Choose demo");
            ui.Click("Workspace");
            ui.Wait(() => ui.All<MainView>().Any(), "Workspace did not open");
            var workspace = ui.All<MainView>().Single();
            ui.Click("Confirm action");
            ui.Wait(() => workspace.OverlayHost.HasDialog, "Workspace dialog did not open");
            ui.Click("Cancel");
            Switch("Mail", "Project meeting", "Max Orlov");
            window.Width = 360;
            ui.Pump();
            ui.Click("Choose demo");
            ui.Click("Sign up");
            ui.Wait(() => ui.Has("Start"), "Missing mobile demo");
            ui.Click("Choose demo");
            ui.Click("Mail");
            ui.Wait(() => ui.Has("Max Orlov"), "Returning to mobile mail lost the selected message");
            var showcase = ui.All<ShowcaseView>().Single();
            ui.Expect(showcase.TryBack(), "Mobile Back should leave the message");
            ui.Wait(() => ui.Has("Plans for the week"), "Back did not show the inbox");
            catalog.Shell.SelectedItem = catalog.Overview;
            ui.Pump();
            catalog.Shell.SelectedItem = catalog.Showcase;
            ui.Wait(() => ui.Has("Plans for the week"), "Empty inbox after leaving the showcase");
            ui.Click("Plans for the week");
            ui.Wait(() => ui.Has("Anna Volkova"), "Message did not open on mobile");
        }
        finally
        {
            window.Content = null;
            var disposal = catalog.DisposeAsync().AsTask();
            SampleVerification.WaitUntil(() => disposal.IsCompleted);
            disposal.GetAwaiter().GetResult();
            window.Close();
            Strings.English = language;
        }

        Console.WriteLine("Showcase interactions passed.");
    }
}
