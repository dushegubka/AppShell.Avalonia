namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class ReportsVerification
{
    private const string Failure = "Reports must open the selected item, then return to the list and Documents.";

    internal static void Run(MainWindow window)
    {
        var nav = window.Session.Navigation;
        window.Width = 380;
        SampleVerification.Require(SampleVerification.Complete(nav.SelectSectionAsync(new ShellSectionId("reports"))) ==
                                   NavigationResult.Completed, Failure);
        window.UpdateLayout();
        var controls = window.GetVisualDescendants().OfType<Control>().ToArray();
        var list = controls.OfType<ListBox>().Single(item => item.Name == "ReportList");
        var details = controls.Single(item => item.Name == "ReportDetails");
        window.Height = 360;
        window.ShowNavigationEvents();
        window.UpdateLayout();
        SampleVerification.Require(list.Bounds.Bottom <= list.GetVisualParent()!.Bounds.Height, Failure);
        window.ShowNavigationEvents(false);
        window.Height = 620;
        window.UpdateLayout();
        list.SelectedIndex = 0;
        SampleVerification.WaitUntil(() => details.IsEffectivelyVisible && !list.IsEffectivelyVisible, Failure);
        SampleVerification.Complete(nav.GoBackAsync());
        SampleVerification.WaitUntil(() => list.IsEffectivelyVisible && !details.IsEffectivelyVisible, Failure);
        SampleVerification.Require(list.SelectedIndex == 0, Failure);
        OverlaysVerification.Activate(controls.OfType<Button>().Single(item => item.Name == "ReopenReport"));
        SampleVerification.WaitUntil(() => details.IsEffectivelyVisible && !list.IsEffectivelyVisible, Failure);
        window.Width = 1100;
        SampleVerification.WaitUntil(() => details.IsEffectivelyVisible && list.IsEffectivelyVisible, Failure);
        list.SelectedIndex = 1;
        window.Width = 380;
        SampleVerification.WaitUntil(() => details.IsEffectivelyVisible && !list.IsEffectivelyVisible, Failure);
        SampleVerification.Complete(nav.GoBackAsync());
        SampleVerification.Complete(nav.GoBackAsync());
        SampleVerification.Require(nav.Current.Section == new ShellSectionId("documents"), Failure);
    }
}
