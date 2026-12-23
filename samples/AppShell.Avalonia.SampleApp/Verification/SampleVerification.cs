namespace AppShell.Avalonia.SampleApp.Verification;

using System.Diagnostics;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class SampleVerification
{
    private const string LayoutError = "Changing menu layouts must preserve the open document and section.";

    private const string SelectionError = "Keyboard selection and accessible tab names must agree.";

    internal const string NavigationError = "The open document must survive layout changes and close on Back.";

    private const string FocusError = "Escape must dismiss the dialog and restore focus.";

    private const string PageVisibilityError = "The active page must control navigation until Back restores the root.";

    private const string PendingError = "The expected operation did not complete.";

    internal const string DocumentName = "Verification document";

    private const string SuccessMessage =
        "AppShell SampleApp: selection, accessible labels, layout, Back and dialog focus passed.";

    public static void Run()
    {
        var window = new MainWindow(new ShellPageTransitions(Forward: null, Back: null)) { Width = 760 };
        window.Show();
        try
        {
            window.UpdateLayout();
            var shell = window.ShellControl;
            NavigationPerformanceVerification.Run(window);
            var documents = (ShellSection)shell.Items[0]!;
            var firstLevel = shell.NavigationTree;
            Require(firstLevel.Any(group => group.Children.Any(child =>
                child.Group is not null && child.Children.Count > 0)), LayoutError);
            var buttons = shell.GetVisualDescendants().OfType<Button>()
                .Where(button => button.IsEffectivelyVisible && button.DataContext is NavigationNode)
                .ToArray();
            var documentsTab = buttons.Single(button => ReferenceEquals(button.DataContext, firstLevel[0]));
            var settingsTab = buttons.Single(button => ReferenceEquals(button.DataContext, firstLevel[1]));
            Require(ControlAutomationPeer.CreatePeerForElement(documentsTab).GetName() == "Documents" &&
                    ControlAutomationPeer.CreatePeerForElement(settingsTab).GetName() == "Settings", SelectionError);
            Require(documentsTab.Focus(NavigationMethod.Tab), SelectionError);
            window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            Dispatcher.UIThread.RunJobs();
            Require(shell.SelectedIndex == 1, SelectionError);
            window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
            Dispatcher.UIThread.RunJobs();
            Require(shell.SelectedIndex == 0, SelectionError);

            var session = window.Session;
            documents.PageTransition = null;
            Require(
                Complete(session.Navigation.PushAsync(new ShellPageRequest(DocumentName))) ==
                NavigationResult.Completed,
                NavigationError);
            var page = documents.CurrentPage;
            foreach (var (width, menu) in new[]
                     {
                         (420, NavigationMenu.Bar), (600, NavigationMenu.Drawer), (760, NavigationMenu.Tabs),
                         (1000, NavigationMenu.Rail), (1240, NavigationMenu.Sidebar)
                     })
            {
                window.Width = width;
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
                Require(ReferenceEquals(shell.NavigationTree, firstLevel) && shell.NavigationMenu == menu &&
                        ReferenceEquals(shell.SelectedSection, documents) &&
                        ReferenceEquals(documents.CurrentPage, page) && page!.IsAttachedToVisualTree(), LayoutError);
            }

            AppearanceVerification.VerifyThemes(window);
            RailVerification.Run(window);
            DrawerVerification.Run(window);
            WorkspaceVerification.Run(window);
            window.Width = 1000;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Require(shell.TabStripPlacement == Dock.Left &&
                    Equals(session.Navigation.Current.CurrentContent, DocumentName), NavigationError);
            var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            window.RaiseEvent(back);
            WaitUntil(() => !session.Navigation.CanGoBack);
            Require(back.Handled && documents.NavigationStack.Count == 1, NavigationError);

            window.UpdateLayout();
            var opener = documents.GetVisualDescendants().OfType<Button>()
                .First(button => Equals(button.Content, "Confirm action"));
            Require(opener.Focus(NavigationMethod.Tab), FocusError);
            var confirm = session.Dialogs.ConfirmAsync(DocumentName);
            WaitUntil(() =>
                window.OverlayHost.HasDialog && !ReferenceEquals(window.FocusManager.GetFocusedElement(), opener));
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Require(!Complete(confirm) && ReferenceEquals(window.FocusManager.GetFocusedElement(), opener),
                FocusError);
            OverlaysVerification.VerifyOverlays(window);
            NavigationVerification.VerifyNavigationSession(window);
            VerifyPageVisibility(window);
            NavigationVerification.VerifyDocumentEditor(window);
            NavigationVerification.VerifyDependencyInjection();
            LifecycleVerification.Run(window);
            OptionsVerification.VerifyNavigationAndOverlayOptions(window);
            RegionVerification.Run(window);
            ReportsVerification.Run(window);
            Console.WriteLine(SuccessMessage);
        }
        finally
        {
            window.Close();
        }
    }

    private static void VerifyPageVisibility(MainWindow window)
    {
        var shell = window.ShellControl;
        OverlaysVerification.Activate(NavigationVerification.VisibleButton(window, "Rename on page"));
        WaitUntil(() => shell.SelectedSection?.CurrentPage is PageRenameView, PageVisibilityError);
        window.UpdateLayout();
        var page = (PageRenameView)shell.SelectedSection!.CurrentPage!;
        page.GetVisualDescendants().OfType<CheckBox>().Single(box => box.Name == "ShowShellHeader").IsChecked = false;
        window.UpdateLayout();
        Require(!shell.IsHeaderEffectivelyVisible && shell.IsFooterEffectivelyVisible &&
                shell.IsNavigationEffectivelyVisible && NavigationPage.GetHasNavigationBar(page), PageVisibilityError);
        page.GetVisualDescendants().OfType<CheckBox>().Single(box => box.Name == "ShowShellFooter").IsChecked = false;
        page.GetVisualDescendants().OfType<CheckBox>().Single(box => box.Name == "ShowSections").IsChecked = false;
        page.GetVisualDescendants().OfType<CheckBox>().Single(box => box.Name == "ShowHeader").IsChecked = false;
        window.UpdateLayout();
        Require(!shell.IsNavigationEffectivelyVisible && !shell.IsFooterEffectivelyVisible &&
                !NavigationPage.GetHasNavigationBar(page),
            PageVisibilityError);

        OverlaysVerification.Activate(NavigationVerification.VisibleButton(window, "Back"));
        WaitUntil(() => shell.IsNavigationEffectivelyVisible && shell.IsHeaderEffectivelyVisible &&
                        shell.IsFooterEffectivelyVisible && !window.Session.Navigation.CanGoBack,
            PageVisibilityError);
    }

    internal static T Complete<T>(Task<T> task)
    {
        WaitUntil(() => task.IsCompleted);
        return task.GetAwaiter().GetResult();
    }

    internal static void WaitUntil(Func<bool> done, string error = PendingError)
    {
        var timeout = Stopwatch.StartNew();
        while (!done() && timeout.Elapsed < TimeSpan.FromSeconds(5))
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(2);
        }

        Require(done(), error);
    }

    internal static void Require(bool expected, string message)
    {
        if (!expected)
        {
            throw new InvalidOperationException(message);
        }
    }
}
