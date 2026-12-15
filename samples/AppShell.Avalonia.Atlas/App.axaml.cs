namespace AppShell.Avalonia.Atlas;

using global::Avalonia.Controls;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Markup.Xaml;
using global::Avalonia.Threading;
using Composition;
using Microsoft.Extensions.DependencyInjection;
using Views;
using Verification;

public sealed partial class App : global::Avalonia.Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = AtlasComposition.Create();
            var scope = services.CreateAsyncScope();
            var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
            var exitCode = 0;
            desktop.MainWindow = window;
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            // A cancellable lifetime shutdown otherwise continues before async page scopes are released.
            var closePosted = false;
            window.Closing += (_, args) =>
            {
                if (args.Cancel || args.CloseReason != WindowCloseReason.ApplicationShutdown)
                {
                    return;
                }

                args.Cancel = true;
                if (!closePosted)
                {
                    closePosted = true;
                    Dispatcher.UIThread.Post(() =>
                    {
                        window.Close();
                        closePosted = false;
                    });
                }
            };
            window.Closed += async (_, _) =>
            {
                try
                {
                    await using var application = services;
                    await scope.DisposeAsync();
                }
                catch (Exception error)
                {
                    System.Diagnostics.Trace.TraceError(error.ToString());
                    exitCode = 1;
                }
                finally
                {
                    desktop.Shutdown(exitCode);
                }
            };

            if (desktop.Args is [Program.VerifyOption])
            {
                _ = Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    try
                    {
                        await AtlasVerification.RunAsync(window);
                    }
                    catch (Exception error)
                    {
                        Console.Error.WriteLine(error);
                        exitCode = 1;
                    }
                    finally
                    {
                        window.Close();
                    }
                }, DispatcherPriority.Background);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
