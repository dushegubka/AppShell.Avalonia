namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class LifecycleVerification
{
    private const string Error = "Lifecycle activation, search and retry must work through compiled bindings.";
    private const string SearchTerm = "Kyoto";

    internal static void Run(MainWindow window)
    {
        var shell = window.ShellControl;
        var section = shell.Items.OfType<ShellSection>().SingleOrDefault(item => item.Header is "Lifecycle");
        SampleVerification.Require(section is not null, Error);
        shell.SelectedItem = section;
        window.UpdateLayout();
        var page = section!.CurrentPage!;
        var life = AppShell.GetLifecycle(page);
        SampleVerification.Require(life?.IsActive == true && AppShell.GetLifecycle(section)?.IsActive == true, Error);
        var search = page.GetVisualDescendants().OfType<TextBox>().Single();
        var fail = page.GetVisualDescendants().OfType<CheckBox>().Single();
        fail.IsChecked = true;
        search.Text = SearchTerm;
        var retry = page.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "RetrySearch");
        SampleVerification.WaitUntil(() => retry.IsEffectivelyEnabled && retry.IsVisible, Error);
        OverlaysVerification.Activate(retry);
        SampleVerification.WaitUntil(() => page.GetVisualDescendants().OfType<TextBlock>()
            .Any(text => text.Name == "SearchResults" && text.Text == SearchTerm), Error);
        shell.SelectedIndex = 0;
        SampleVerification.Require(!life!.IsActive, Error);
        shell.SelectedItem = section;
        window.UpdateLayout();
        SampleVerification.Require(life.IsActive && !life.IsRemoved, Error);
        shell.SelectedIndex = 0;
    }
}
