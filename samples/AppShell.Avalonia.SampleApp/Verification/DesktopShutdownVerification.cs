namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Headless;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class DesktopShutdownVerification
{
    private const string VerificationFailed =
        "The desktop lifetime exited before the page scope finished asynchronous disposal.";

    private const string PageContent = "Shutdown verification";
    private const string SuccessMessage = "AppShell SampleApp: desktop shutdown waited for page scope disposal.";

    private static void VerifyComparisonWindows(MainWindow window, IClassicDesktopStyleApplicationLifetime desktop)
    {
        const string WindowError =
            "Open second window must reuse the section choice and create an independent session.";
        var original = window.ShellControl.SelectedSection!;
        window.ShowNavigationEvents();
        window.UpdateLayout();
        var open = window.EventsPanel.OpenWindow;
        var rejected = false;
        try
        {
            open.Command!.Execute(new ShellSection { Id = "missing" });
        }
        catch (InvalidOperationException)
        {
            rejected = true;
        }

        SampleVerification.Require(rejected && open.IsEnabled, WindowError);
        foreach (var section in window.ShellControl.Items.OfType<ShellSection>().Take(2))
        {
            window.ShellControl.SelectedItem = section;
            SampleVerification.Require(open.Command is not null &&
                                       ReferenceEquals(open.CommandParameter, section), WindowError);
            OverlaysVerification.Activate(open);
            var other = desktop.Windows.OfType<MainWindow>().Single(item => item != window);
            SampleVerification.Require(other.ShellControl.SelectedSection?.Id == section.Id &&
                                       other.Session != window.Session && !open.IsEnabled, WindowError);
            other.Close();
            SampleVerification.WaitUntil(() => open.IsEnabled, WindowError);
        }

        window.ShellControl.SelectedItem = original;
    }

    public static int Run()
    {
        var pageScope = new DeferredPageScope();
        var releasedBeforeExit = false;
        var deferred = false;
        Exception? failure = null;
        var exitCode = AppBuilder.Configure<App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions())
            .StartWithClassicDesktopLifetime([], desktop =>
            {
                desktop.Exit += (_, _) => releasedBeforeExit = pageScope.Released;
                desktop.Startup += (_, _) => Dispatcher.UIThread.Post(async () =>
                {
                    try
                    {
                        var window = (MainWindow)desktop.MainWindow!;
                        window.Content = window.Workspace;
                        window.UpdateLayout();
                        Dispatcher.UIThread.RunJobs();
                        VerifyComparisonWindows(window, desktop);
                        window.ShellControl.SelectedSection!.PageTransition = null;
                        var request = new ShellPageRequest(_ => ValueTask.FromResult(
                            new ShellPageContent(PageContent, Lifetime: pageScope)));
                        if (await window.Session.Navigation.PushAsync(request) != NavigationResult.Completed)
                        {
                            throw new InvalidOperationException(VerificationFailed);
                        }

                        var vetoed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                        var closingAgain = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                        window.Closing += ObserveClose;
                        deferred = !desktop.TryShutdown();
                        await vetoed.Task.WaitAsync(TimeSpan.FromSeconds(5));
                        deferred &= !desktop.TryShutdown();
                        await closingAgain.Task.WaitAsync(TimeSpan.FromSeconds(5));
                        window.Closing -= ObserveClose;

                        void ObserveClose(object? sender, WindowClosingEventArgs args)
                        {
                            if (args.CloseReason == WindowCloseReason.ApplicationShutdown)
                            {
                                return;
                            }

                            if (vetoed.TrySetResult())
                            {
                                args.Cancel = true;
                            }
                            else
                            {
                                closingAgain.TrySetResult();
                            }
                        }
                    }
                    catch (Exception exception)
                    {
                        failure = exception;
                        desktop.Shutdown(1);
                    }
                    finally
                    {
                        pageScope.AllowRelease();
                    }
                }, DispatcherPriority.Loaded);
            });

        if (failure is not null || exitCode != 0 || !deferred || !releasedBeforeExit)
        {
            throw new InvalidOperationException(VerificationFailed, failure);
        }

        Console.WriteLine(SuccessMessage);
        return exitCode;
    }
}
