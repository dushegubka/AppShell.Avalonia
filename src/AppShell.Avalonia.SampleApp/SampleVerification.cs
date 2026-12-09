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
    private const string SuccessMessage = "AppShell: rendered tab placement, selection, independent stacks and PopAsync passed.";

    public static void Run()
    {
        var window = new SampleWindow();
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

            var document = new ContentPage();
            documents.PageTransition = null;
            Complete(documents.PushAsync(document));
            Require(settings.NavigationStack.Count == 1, IndependentHistoryError);

            shell.SelectedIndex = 1;
            window.Width = 1000;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Require(shell.TabPlacement == TabPlacement.Left, WidePlacementError);
            VerifyTabPositions(shell, horizontal: false);
            Require(ReferenceEquals(shell.SelectedPage, settings), SelectionError);

            shell.SelectedIndex = 0;
            Require(ReferenceEquals(documents.NavigationStack.Last(), document), HistoryError);
            Complete(documents.PopAsync());
            Require(!documents.CanGoBack && ReferenceEquals(documents.NavigationStack.Single(), root), BackError);
            Console.WriteLine(SuccessMessage);
        }
        finally
        {
            window.Close();
        }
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

    private static void Complete(Task transition)
    {
        var timer = Stopwatch.StartNew();
        while (!transition.IsCompleted && timer.Elapsed < TimeSpan.FromSeconds(5))
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(2);
        }

        Require(transition.IsCompleted, TransitionTimeoutError);
        transition.GetAwaiter().GetResult();
    }

    private static void Require(bool expected, string message)
    {
        if (!expected)
        {
            throw new InvalidOperationException(message);
        }
    }
}
