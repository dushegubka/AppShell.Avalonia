namespace AppShell.Avalonia.SampleApp.Verification;

using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.SampleApp.Views;

internal static partial class SampleVerification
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

    private static void VerifyNavigationAndOverlayOptions(MainWindow window)
    {
        var session = window.Session;
        var settings = (ShellSection)window.ShellControl.Items[1]!;
        settings.PageTransition = null;
        Require(Complete(session.Navigation.SelectSectionAsync(new ShellSectionId("navigation-demo"))) ==
                NavigationResult.Completed, OptionsError);
        var demo = window.ShellControl.SelectedSection!;
        demo.PageTransition = null;

        Activate(VisibleButton(window, "Open editor"));
        WaitUntil(() => demo.NavigationStack.Count == 2 && !demo.IsNavigating, OpeningOptionsEditor);
        var editor = demo.CurrentPage;
        Activate(VisibleButton(window, "Open details"));
        WaitUntil(() => demo.NavigationStack.Count == 3 && !demo.IsNavigating, OpeningOptionsDetails);
        Activate(VisibleButton(window, "Open review"));
        WaitUntil(() => demo.NavigationStack.Count == 4 && !demo.IsNavigating, OpeningOptionsReview);
        Activate(VisibleButton(window, "Reopen the same editor"));
        WaitUntil(() => demo.NavigationStack.Count == 2 && !demo.IsNavigating, ReopeningOptionsEditor);
        Require(ReferenceEquals(demo.CurrentPage, editor), OptionsError);

        Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed, OptionsError);
        Activate(VisibleButton(window, "Open settings details in Settings"));
        WaitUntil(() => ReferenceEquals(window.ShellControl.SelectedSection, settings) &&
                        settings.NavigationStack.Count == 2 && !settings.IsNavigating, OpeningOptionsSection);
        Require(demo.NavigationStack.Count == 1, OptionsError);

        Activate(VisibleButton(window, "Back to Settings"));
        WaitUntil(() => settings.NavigationStack.Count == 1 && session.Navigation.CanGoBack, OptionsError);
        Require(ReferenceEquals(window.ShellControl.SelectedSection, settings), OptionsError);
        Activate(VisibleButton(window, "Back from Settings"));
        WaitUntil(() => ReferenceEquals(window.ShellControl.SelectedSection, demo), OptionsError);

        Require(Complete(session.Navigation.SelectSectionAsync(new ShellSectionId("documents"))) ==
                NavigationResult.Completed, OptionsError);
        Activate(VisibleButton(window, "Resizable filters"));
        WaitUntil(() => window.OverlayHost.BottomSheet?.CanResizeBottomSheet == true, OpeningOptionsSheet);
        var sheet = window.OverlayHost.BottomSheet;
        Require(Complete(session.BottomSheets.SetDetentAsync(1)) &&
                ReferenceEquals(sheet, window.OverlayHost.BottomSheet), OptionsError);
        Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed, OptionsError);

        Activate(VisibleButton(window, "Show progress toast"));
        WaitUntil(() => window.OverlayHost.Toasts.Any(toast => toast.HasProgress), UpdatingOptionsToast);
        var progress = window.OverlayHost.Toasts.First(toast => toast.HasProgress);
        WaitUntil(() => !progress.HasProgress, UpdatingOptionsToast);
        Require(window.OverlayHost.Toasts.Contains(progress), OptionsError);
    }
}
