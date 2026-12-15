namespace AppShell.Avalonia.Meridian.Verification;

using global::Avalonia;
using global::Avalonia.Headless;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

internal sealed class ShutdownProbe : IAsyncDisposable
{
    private const string ProbeContent = "Проверка завершения работы";
    private bool _released;

    public static int Run()
    {
        var scope = new ShutdownProbe();
        var releasedBeforeExit = false;
        var deferred = false;
        var code = AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions())
            .StartWithClassicDesktopLifetime([], desktop =>
            {
                desktop.Exit += (_, _) => releasedBeforeExit = scope._released;
                desktop.Startup += (_, _) => Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    try
                    {
                        var shell = desktop.MainWindow!.GetVisualDescendants().OfType<AppShell>().Single();
                        var request = new ShellPageRequest(_ => ValueTask.FromResult(
                            new ShellPageContent(ProbeContent, Lifetime: scope)));
                        var opened = await shell.ShellNavigation.PushAsync(request);
                        deferred = !desktop.TryShutdown() && opened == NavigationResult.Completed;
                    }
                    catch (Exception error)
                    {
                        Console.Error.WriteLine(error);
                        desktop.Shutdown(1);
                    }
                }, DispatcherPriority.Background);
            });

        return code == 0 && releasedBeforeExit && deferred ? 0 : 1;
    }

    public async ValueTask DisposeAsync()
    {
        await Task.Yield();
        _released = true;
    }
}
