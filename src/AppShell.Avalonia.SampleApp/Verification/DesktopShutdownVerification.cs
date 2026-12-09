namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Headless;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class DesktopShutdownVerification
{
    private const string VerificationFailed = "The desktop lifetime exited before the page scope finished asynchronous disposal.";
    private const string PageContent = "Shutdown verification";
    private const string SuccessMessage = "AppShell SampleApp: desktop shutdown waited for page scope disposal.";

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

    private sealed class DeferredPageScope : IAsyncDisposable
    {
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public bool Released { get; private set; }
        public void AllowRelease() => _release.TrySetResult();

        public async ValueTask DisposeAsync()
        {
            await _release.Task;
            Released = true;
        }
    }
}
