namespace AppShell.Avalonia.SampleApp.Verification;

using System.Diagnostics;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Input.Raw;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using AppShell.Avalonia.Controls;
using AppShell.Avalonia.Navigation;
using AppShell.Avalonia.Overlays;
using AppShell.Avalonia.SampleApp.Views;

internal static partial class SampleVerification
{
    private const string SelectionError = "Keyboard selection and accessible tab names must agree.";
    private const string NavigationError = "The open document must survive layout changes and close on Back.";
    private const string FocusError = "Escape must dismiss the dialog and restore focus.";
    private const string PendingError = "The expected operation did not complete.";
    private const string DocumentName = "Verification document";
    private const string SuccessMessage = "AppShell SampleApp: selection, accessible labels, layout, Back and dialog focus passed.";

    public static void Run()
    {
        var window = new MainWindow(new ShellPageTransitions(Forward: null, Back: null));
        window.Show();
        try
        {
            window.UpdateLayout();
            var shell = window.ShellControl;
            var documents = (ShellSection)shell.Items[0]!;
            var settingsTab = (TabItem)shell.ContainerFromIndex(1)!;
            var documentsTab = (TabItem)shell.ContainerFromIndex(0)!;
            Require(ControlAutomationPeer.CreatePeerForElement(documentsTab)?.GetName() == "Documents" &&
                ControlAutomationPeer.CreatePeerForElement(settingsTab)?.GetName() == "Settings", SelectionError);
            Require(documentsTab.Focus(NavigationMethod.Tab), SelectionError);
            window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            Dispatcher.UIThread.RunJobs();
            Require(shell.SelectedIndex == 1, SelectionError);
            window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
            Dispatcher.UIThread.RunJobs();
            Require(shell.SelectedIndex == 0, SelectionError);

            var session = window.Session;
            documents.PageTransition = null;
            Require(Complete(session.Navigation.PushAsync(new ShellPageRequest(DocumentName))) == NavigationResult.Completed,
                NavigationError);
            window.Width = 1000;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Require(shell.TabPlacement == TabPlacement.Left &&
                Equals(session.Navigation.Current.CurrentContent, DocumentName), NavigationError);
            var back = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            window.RaiseEvent(back);
            WaitUntil(() => !session.Navigation.CanGoBack);
            Require(back.Handled && documents.NavigationStack.Count == 1, NavigationError);

            window.UpdateLayout();
            var opener = documents.GetVisualDescendants().OfType<Button>().First(button => Equals(button.Content, "Confirm action"));
            Require(opener.Focus(NavigationMethod.Tab), FocusError);
            var confirm = session.Dialogs.ConfirmAsync(DocumentName);
            WaitUntil(() => window.OverlayHost.HasDialog && window.FocusManager?.GetFocusedElement() != opener);
            window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Require(!Complete(confirm) && ReferenceEquals(window.FocusManager?.GetFocusedElement(), opener), FocusError);
            VerifyOverlays(window);
            VerifyNavigationSession(window);
            VerifyDocumentEditor(window);
            VerifyDependencyInjection();
            VerifyNavigationAndOverlayOptions(window);
            VerifyGuardedDelivery(window, bottomSheet: false);
            VerifyGuardedDelivery(window, bottomSheet: true);
            Console.WriteLine(SuccessMessage);
        }
        finally
        {
            window.Close();
        }
    }

    private static T Complete<T>(Task<T> task)
    {
        WaitUntil(() => task.IsCompleted);
        return task.GetAwaiter().GetResult();
    }

    private static void WaitUntil(Func<bool> done, string error = PendingError)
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

    private static void Require(bool expected, string message)
    {
        if (!expected)
        {
            throw new InvalidOperationException(message);
        }
    }
}
