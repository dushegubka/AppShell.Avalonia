namespace AppShell.Avalonia.SampleApp;

using System.Diagnostics;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

internal static class SampleVerification
{
    private const string CompactPlacementError = "Compact navigation should be at the bottom.";
    private const string WidePlacementError = "Wide navigation should be at the left.";
    private const string SelectionError = "The selected section should survive a resize.";
    private const string HistoryError = "Section history should survive selection and layout changes.";
    private const string IndependentHistoryError = "Opening a document should leave Settings at its root.";
    private const string TransitionTimeoutError = "The navigation transition timed out.";
    private const string BackError = "Back should return to the section root.";
    private const string ResultError = "The navigation service returned an unexpected result.";
    private const string WindowIsolationError = "Navigation in one window must leave the other window unchanged.";
    private const string DataTemplateError = "The page should present the supplied view model through the application's data template.";
    private const string DocumentTitle = "Verified document";
    private const string DocumentBody = "Text from the supplied model.";
    private const string ModalError = "Back should close the modal ahead of the page stack.";
    private const string InstanceError = "Navigation should publish the active model instance, even for equal data.";
    private const string SuccessMessage = "AppShell: view-model navigation, rendered placement, independent windows and Back passed.";

    public static void Run()
    {
        var session = new AppShellSession();
        var window = new SampleWindow(session);
        window.Show();
        try
        {
            var shell = (AppShell)window.Content!;
            var documents = (ShellSection)shell.Pages!.First();
            var settings = (ShellSection)shell.Pages!.Last();
            var root = documents.NavigationStack.Single();
            window.UpdateLayout();
            Require(shell.TabPlacement == TabPlacement.Bottom, CompactPlacementError);
            VerifyTabPositions(shell, horizontal: true);

            var model = new SampleDetails(DocumentTitle, DocumentBody);
            documents.PageTransition = null;
            Require(Complete(session.Navigation.PushAsync(new ShellPageRequest(model))) == NavigationResult.Completed,
                ResultError);
            Require(session.Navigation.Current.Section == new ShellSectionId("documents") &&
                session.Navigation.CanGoBack && ReferenceEquals(session.Navigation.Current.CurrentContent, model), ResultError);
            var document = documents.NavigationStack.Last();
            window.UpdateLayout();
            Require(window.GetVisualDescendants().OfType<TextBlock>().Any(text =>
                text.IsEffectivelyVisible && text.Text == DocumentBody), DataTemplateError);
            var equalModel = new SampleDetails(DocumentTitle, DocumentBody);
            Require(Complete(session.Navigation.PushAsync(new ShellPageRequest(equalModel))) == NavigationResult.Completed,
                ResultError);
            Require(ReferenceEquals(session.Navigation.Current.CurrentContent, equalModel), InstanceError);
            Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed &&
                ReferenceEquals(session.Navigation.Current.CurrentContent, model), InstanceError);
            Require(settings.NavigationStack.Count == 1, IndependentHistoryError);

            Require(Complete(session.Navigation.SelectSectionAsync(new ShellSectionId("settings"))) ==
                NavigationResult.Completed, ResultError);
            window.Width = 1000;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Require(shell.TabPlacement == TabPlacement.Left, WidePlacementError);
            VerifyTabPositions(shell, horizontal: false);
            Require(ReferenceEquals(shell.SelectedPage, settings), SelectionError);

            shell.SelectedIndex = 0;
            Require(session.Navigation.Current.Section == new ShellSectionId("documents"), SelectionError);
            Require(ReferenceEquals(documents.NavigationStack.Last(), document), HistoryError);
            Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed, ResultError);
            Require(!documents.CanGoBack && ReferenceEquals(documents.NavigationStack.Single(), root), BackError);
            documents.ModalTransition = null;
            var modalContent = new SampleDetails(DocumentTitle, DocumentBody);
            var modal = new ContentPage { Content = modalContent };
            Complete(WithResultAsync(documents.PushModalAsync(modal)));
            Require(session.Navigation.CanGoBack &&
                ReferenceEquals(session.Navigation.Current.CurrentContent, modalContent), ModalError);
            Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.Completed &&
                documents.ModalStack.Count == 0 && ReferenceEquals(documents.NavigationStack.Single(), root), ModalError);
            Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.NoHistory, ResultError);
            Require(Complete(session.Navigation.SelectSectionAsync(new ShellSectionId("missing"))) ==
                NavigationResult.UnknownSection, ResultError);

            var otherSession = new AppShellSession();
            var otherWindow = new SampleWindow(otherSession);
            otherWindow.Show();
            try
            {
                Require(Complete(otherSession.Navigation.SelectSectionAsync(new ShellSectionId("settings"))) ==
                    NavigationResult.Completed, ResultError);
                Require(session.Navigation.Current.Section == new ShellSectionId("documents"), WindowIsolationError);
            }
            finally
            {
                otherWindow.Close();
            }

            Console.WriteLine(SuccessMessage);
        }
        finally
        {
            window.Close();
        }

        Require(Complete(session.Navigation.GoBackAsync()) == NavigationResult.HostUnavailable, ResultError);
    }

    private static async Task<bool> WithResultAsync(Task operation)
    {
        await operation;
        return true;
    }

    private static void VerifyTabPositions(AppShell shell, bool horizontal)
    {
        var tabs = shell.GetVisualDescendants().OfType<TabItem>().Where(tab => tab.IsEffectivelyVisible).ToArray();
        var first = tabs.ElementAtOrDefault(0)?.TranslatePoint(default, shell);
        var second = tabs.ElementAtOrDefault(1)?.TranslatePoint(default, shell);
        var valid = first is { } start && second is { } end &&
            (horizontal ? start.X < end.X && Math.Abs(start.Y - end.Y) < 1 :
                start.Y < end.Y && Math.Abs(start.X - end.X) < 1);
        Require(valid, horizontal ? CompactPlacementError : WidePlacementError);
    }

    private static T Complete<T>(Task<T> transition)
    {
        var timer = Stopwatch.StartNew();
        while (!transition.IsCompleted && timer.Elapsed < TimeSpan.FromSeconds(5))
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(2);
        }

        Require(transition.IsCompleted, TransitionTimeoutError);
        return transition.GetAwaiter().GetResult();
    }

    private static void Require(bool expected, string message)
    {
        if (!expected)
        {
            throw new InvalidOperationException(message);
        }
    }
}
