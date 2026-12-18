namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class DrawerVerification
{
    private const string Missing = "The sample must expose a working panel on each of the four edges.";
    private const string SearchFailure = "Search must filter documents inside the top drawer.";
    private const string DismissFailure = "Back must dismiss the last opened drawer and keep the open document.";

    internal static void Run(MainWindow window)
    {
        var shell = window.ShellControl;
        var page = shell.SelectedSection!.CurrentPage;
        var drawers = shell.Drawers;
        SampleVerification.Require(drawers.Count == 4 && drawers.Select(d => d.DrawerPlacement).Distinct().Count() == 4,
            Missing);

        foreach (var drawer in drawers)
        {
            drawer.SetCurrentValue(DrawerPage.IsOpenProperty, true);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }

        SampleVerification.Require(drawers.All(d => d.IsOpen), Missing);
        var search = drawers.Single(d => d.DrawerPlacement == DrawerPlacement.Top);
        var query = search.GetVisualDescendants().OfType<TextBox>().Single();
        query.SetCurrentValue(TextBox.TextProperty, "inv");
        Dispatcher.UIThread.RunJobs();
        SampleVerification.Require(search.GetVisualDescendants().OfType<TextBlock>()
            .Any(text => text.Text == "Invoice"), SearchFailure);

        for (var index = drawers.Count - 1; index >= 0; index--)
        {
            var result = SampleVerification.Complete(window.Session.Navigation.GoBackAsync());
            Dispatcher.UIThread.RunJobs();
            SampleVerification.Require(result == NavigationResult.Completed && !drawers[index].IsOpen &&
                                       drawers.Count(d => d.IsOpen) == index &&
                                       ReferenceEquals(page, shell.SelectedSection.CurrentPage), DismissFailure);
        }
    }
}
