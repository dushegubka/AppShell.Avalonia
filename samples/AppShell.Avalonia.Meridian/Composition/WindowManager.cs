namespace AppShell.Avalonia.Meridian.Composition;

using global::Avalonia.Controls;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Meridian.Traffic;
using global::AppShell.Avalonia.Meridian.Views;
using global::AppShell.Avalonia.Meridian.ViewModels;
using global::AppShell.Avalonia.Meridian.Verification;

internal sealed class WindowManager
{
    private readonly IClassicDesktopStyleApplicationLifetime _desktop;
    private readonly ServiceProvider _services;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _clock;
    private int _owners;
    private int _exitCode;

    public WindowManager(IClassicDesktopStyleApplicationLifetime desktop)
    {
        _desktop = desktop;
        _desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        _services = MeridianComposition.Create();
        _clock = _services.GetRequiredService<TrafficClock>().RunAsync(_stop.Token);
    }

    public void Start()
    {
        var window = Create();
        _desktop.MainWindow = window;
        if (_desktop.Args is [Program.VerifyOption])
        {
            _ = Dispatcher.UIThread.InvokeAsync(() => VerifyAsync(window), DispatcherPriority.Background);
        }
    }

    private async Task VerifyAsync(MainWindow window)
    {
        try
        {
            await MeridianVerification.RunAsync(window);
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            _exitCode = 1;
        }
        finally
        {
            window.Close();
        }
    }

    private void OpenAnother(object? sender, EventArgs args) => Create().Show();

    private MainWindow Create()
    {
        var scope = _services.CreateAsyncScope();
        var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
        var desk = scope.ServiceProvider.GetRequiredService<WorkspaceViewModel>();
        desk.NewWindowRequested += OpenAnother;
        _owners++;
        var closing = false;
        window.Closing += (_, args) =>
        {
            if (args.Cancel || args.CloseReason != WindowCloseReason.ApplicationShutdown)
            {
                return;
            }

            // Only defer our own shutdown. Canceling OSShutdown would veto the system request.
            args.Cancel = true;
            if (!closing)
            {
                closing = true;
                Dispatcher.UIThread.Post(() =>
                {
                    foreach (var active in _desktop.Windows.ToArray())
                    {
                        active.Close();
                    }

                    closing = false;
                });
            }
        };

        window.Closed += async (_, _) =>
        {
            desk.NewWindowRequested -= OpenAnother;
            try
            {
                await scope.DisposeAsync();
            }
            catch (Exception error)
            {
                Report(error);
            }

            if (--_owners == 0)
            {
                await ShutdownAsync();
            }
        };
        return window;
    }

    private async Task ShutdownAsync()
    {
        try
        {
            _stop.Cancel();
            await _clock;
            await _services.DisposeAsync();
        }
        catch (Exception error)
        {
            Report(error);
        }
        finally
        {
            _stop.Dispose();
            _desktop.Shutdown(_exitCode);
        }
    }

    private void Report(Exception error)
    {
        System.Diagnostics.Trace.TraceError(error.ToString());
        _exitCode = 1;
    }
}
