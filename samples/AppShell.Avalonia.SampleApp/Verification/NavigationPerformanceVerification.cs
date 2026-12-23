namespace AppShell.Avalonia.SampleApp.Verification;

using System.Globalization;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class NavigationPerformanceVerification
{
    // Broad ceilings catch mass subscription-list copies without depending on CPU speed or frame timing.
    private const long MaximumResizeBytes = 16L * 1024 * 1024;
    private const long MaximumSelectionBytes = 4L * 1024 * 1024;
    private const string ResizeError = "One adaptive menu change allocated {0:N0} bytes on the UI thread.";
    private const string SelectionError = "A repeated section change allocated {0:N0} bytes on the UI thread.";

    private const string WrongMenu =
        "The sample must cross the Rail and Sidebar breakpoint without replacing the open page.";

    private const string WrongSection = "A round trip through Settings must return to the same Documents page.";

    internal static void Run(MainWindow window)
    {
        var originalWidth = window.Width;
        var shell = window.ShellControl;
        var page = shell.SelectedSection!.CurrentPage;
        Resize(1039);
        Resize(1040);
        foreach (var (width, expected) in new[] { (1039, NavigationMenu.Rail), (1040, NavigationMenu.Sidebar) })
        {
            var start = GC.GetAllocatedBytesForCurrentThread();
            Resize(width);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - start;
            SampleVerification.Require(
                shell.NavigationMenu == expected && ReferenceEquals(page, shell.SelectedSection?.CurrentPage),
                WrongMenu);
            SampleVerification.Require(allocated <= MaximumResizeBytes,
                string.Format(CultureInfo.InvariantCulture, ResizeError, allocated));
        }

        Select(1);
        Select(0);
        foreach (var index in new[] { 1, 0 })
        {
            var start = GC.GetAllocatedBytesForCurrentThread();
            Select(index);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - start;
            SampleVerification.Require(shell.SelectedIndex == index && shell.SelectedSection!.IsEffectivelyVisible,
                WrongSection);
            SampleVerification.Require(allocated <= MaximumSelectionBytes,
                string.Format(CultureInfo.InvariantCulture, SelectionError, allocated));
        }

        SampleVerification.Require(ReferenceEquals(page, shell.SelectedSection?.CurrentPage), WrongSection);
        Resize(originalWidth);

        void Resize(double width)
        {
            window.Width = width;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }

        void Select(int index)
        {
            shell.SelectItemCommand.Execute(shell.Items[index]);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }
    }
}
