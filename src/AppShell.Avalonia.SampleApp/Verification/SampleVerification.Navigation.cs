namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.SampleApp.Views;

internal static partial class SampleVerification
{
    private const string GuardError = "A rejected section change must preserve the active document.";
    private const string ScopeError = "A page scope must survive theme changes and be released exactly once on Back.";
    private const string IsolationError = "Selecting a section in one window must leave the other unchanged.";

    private static void VerifyNavigationSession(MainWindow window)
    {
        var navigation = window.Session.Navigation;
        var shell = window.ShellControl;
        var documents = (ShellSection)shell.Items[0]!;
        var document = new object();
        var allowLeave = false;
        var scope = new ObservedScope();
        Require(Complete(navigation.PushAsync(new ShellPageRequest(_ => ValueTask.FromResult(new ShellPageContent(
            document, DocumentName, scope, async _ =>
            {
                await Task.Yield();
                return allowLeave;
            }))))) == NavigationResult.Completed, NavigationError);

        var settings = new ShellSectionId("settings");
        Require(Complete(navigation.SelectSectionAsync(settings)) == NavigationResult.Rejected &&
            ReferenceEquals(navigation.Current.CurrentContent, document), GuardError);
        shell.Theme = (ControlTheme)window.Resources["VerificationShellTheme"]!;
        try
        {
            window.UpdateLayout();
            Require(ReferenceEquals(shell.SelectedSection, documents) && scope.Disposals == 0, ScopeError);
            allowLeave = true;
            Require(Complete(navigation.SelectSectionAsync(settings)) == NavigationResult.Completed, NavigationError);
            Require(Complete(navigation.SelectSectionAsync(new ShellSectionId("documents"))) == NavigationResult.Completed &&
                ReferenceEquals(navigation.Current.CurrentContent, document), NavigationError);
        }
        finally
        {
            shell.Theme = null;
            window.UpdateLayout();
        }

        var other = new MainWindow();
        other.Show();
        try
        {
            Require(Complete(other.Session.Navigation.SelectSectionAsync(settings)) == NavigationResult.Completed &&
                ReferenceEquals(navigation.Current.CurrentContent, document), IsolationError);
        }
        finally
        {
            other.Close();
        }

        Require(Complete(navigation.GoBackAsync()) == NavigationResult.Completed, ScopeError);
        var released = window.Session.WhenPagesReleasedAsync();
        WaitUntil(() => released.IsCompleted);
        released.GetAwaiter().GetResult();
        Require(scope.Disposals == 1, ScopeError);
        Dispatcher.UIThread.RunJobs();
    }

    private sealed class ObservedScope : IAsyncDisposable
    {
        public int Disposals { get; private set; }

        public async ValueTask DisposeAsync()
        {
            await Task.Yield();
            Disposals++;
        }
    }
}
