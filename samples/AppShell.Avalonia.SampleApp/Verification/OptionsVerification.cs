namespace AppShell.Avalonia.SampleApp.Verification;

using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class OptionsVerification
{
    private const string OpeningOptionsEditor = "The navigation demo editor did not open.";

    private const string OpeningOptionsDetails = "The navigation demo details did not open.";

    private const string OpeningOptionsReview = "The navigation demo review did not open.";

    private const string ReopeningOptionsEditor = "Page reuse did not return to the same editor.";

    private const string OpeningOptionsSection = "Navigation to the Settings section did not finish.";

    private const string OpeningOptionsSheet = "The resizable sheet did not open.";

    private const string UpdatingOptionsToast = "The progress toast did not update.";

    private const string OptionsError =
        "Sample navigation and overlay options did not preserve the expected presentation.";

    internal static void VerifyNavigationAndOverlayOptions(MainWindow window)
    {
        var session = window.Session;
        var settings = (ShellSection)window.ShellControl.Items[1]!;
        settings.PageTransition = null;
        SampleVerification.Require(
            SampleVerification.Complete(session.Navigation.SelectSectionAsync(new ShellSectionId("navigation-demo"))) ==
            NavigationResult.Completed, OptionsError);
        var demo = window.ShellControl.SelectedSection!;
        demo.PageTransition = null;

        OverlaysVerification.Activate(NavigationVerification.VisibleButton(window, "Open editor"));
        SampleVerification.WaitUntil(() => demo.NavigationStack.Count == 2 && !demo.IsNavigating, OpeningOptionsEditor);
        var editor = demo.CurrentPage;
        OverlaysVerification.Activate(NavigationVerification.VisibleButton(window, "Open details"));
        SampleVerification.WaitUntil(() => demo.NavigationStack.Count == 3 && !demo.IsNavigating,
            OpeningOptionsDetails);
        OverlaysVerification.Activate(NavigationVerification.VisibleButton(window, "Open review"));
        SampleVerification.WaitUntil(() => demo.NavigationStack.Count == 4 && !demo.IsNavigating, OpeningOptionsReview);
        OverlaysVerification.Activate(NavigationVerification.VisibleButton(window, "Reopen the same editor"));
        SampleVerification.WaitUntil(() => demo.NavigationStack.Count == 2 && !demo.IsNavigating,
            ReopeningOptionsEditor);
        SampleVerification.Require(ReferenceEquals(demo.CurrentPage, editor), OptionsError);

        SampleVerification.Require(
            SampleVerification.Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed, OptionsError);
        OverlaysVerification.Activate(
            NavigationVerification.VisibleButton(window, "Open settings details in Settings"));
        SampleVerification.WaitUntil(() => ReferenceEquals(window.ShellControl.SelectedSection, settings) &&
                                           settings.NavigationStack.Count == 2 && !settings.IsNavigating,
            OpeningOptionsSection);
        SampleVerification.Require(demo.NavigationStack.Count == 1, OptionsError);

        OverlaysVerification.Activate(NavigationVerification.VisibleButton(window, "Back to Settings"));
        SampleVerification.WaitUntil(() => settings.NavigationStack.Count == 1 && session.Navigation.CanGoBack,
            OptionsError);
        SampleVerification.Require(ReferenceEquals(window.ShellControl.SelectedSection, settings), OptionsError);
        OverlaysVerification.Activate(NavigationVerification.VisibleButton(window, "Back from Settings"));
        SampleVerification.WaitUntil(() => ReferenceEquals(window.ShellControl.SelectedSection, demo), OptionsError);

        SampleVerification.Require(
            SampleVerification.Complete(session.Navigation.SelectSectionAsync(new ShellSectionId("documents"))) ==
            NavigationResult.Completed, OptionsError);
        OverlaysVerification.Activate(NavigationVerification.VisibleButton(window, "Resizable filters"));
        SampleVerification.WaitUntil(() => window.OverlayHost.BottomSheet?.CanResizeBottomSheet == true,
            OpeningOptionsSheet);
        var sheet = window.OverlayHost.BottomSheet;
        SampleVerification.Require(SampleVerification.Complete(session.BottomSheets.TrySetCurrentDetentAsync(1)) &&
                                   ReferenceEquals(sheet, window.OverlayHost.BottomSheet), OptionsError);
        SampleVerification.Require(
            SampleVerification.Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed, OptionsError);

        OverlaysVerification.Activate(NavigationVerification.VisibleButton(window, "Show progress toast"));
        SampleVerification.WaitUntil(() => window.OverlayHost.Toasts.Any(toast => toast.HasProgress),
            UpdatingOptionsToast);
        var progress = window.OverlayHost.Toasts.First(toast => toast.HasProgress);
        SampleVerification.WaitUntil(() => !progress.HasProgress, UpdatingOptionsToast);
        SampleVerification.Require(window.OverlayHost.Toasts.Contains(progress), OptionsError);
    }
}
