namespace AppShell.Avalonia.Navigation.Windows;

using global::Avalonia.Controls;
using global::Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Registration;
using Session;

public static class WindowServiceExtensions
{
    internal const string ReusedWindow = "The window factory must return a new window.";
    private const string UntrackedWindow = "The window was not opened by AppShell.";

    /// <summary>Get the close task on the UI thread to await release of the session and any DI scope.
    /// A cancelled close leaves the task pending. Cleanup failures fault the task.</summary>
    /// <remarks>Await the task outside handlers owned by the session. Cleanup waits for those handlers.</remarks>
    public static Task WhenShellWindowClosedAsync(this Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        return WindowCloseCompletion.Get(window)?.Task ?? throw new InvalidOperationException(UntrackedWindow);
    }

    extension(IServiceProvider services)
    {
        /// <summary>Open a registered window on the UI thread in a fresh scope.
        /// Apply its type defaults before resolving the window and its dependencies.
        /// The scope remains alive until Closed, including when Closing is cancelled.</summary>
        /// <remarks>Use scoped or transient registrations only. Complete all registrations before building
        /// the provider. Keep the application running while asynchronous cleanup is in progress.</remarks>
        public async Task<TWindow> OpenShellWindowAsync<TWindow>() where TWindow : Window
        {
            ArgumentNullException.ThrowIfNull(services);
            Dispatcher.UIThread.VerifyAccess();
            services.GetRequiredService<WindowRegistrations>().Validate<TWindow>();
            var scope = services.CreateAsyncScope();
            AppShellSession? session = null;
            TWindow? owned = null;
            var completion = new WindowCloseCompletion();
            Task? release = null;
            try
            {
                var provider = scope.ServiceProvider;
                session = AppShellServiceCollectionExtensions.ResolveRegisteredSession(provider);
                provider.GetKeyedService<WindowSessionOptions>(typeof(TWindow))?.Apply(session);
                var window = provider.GetRequiredService<TWindow>();
                if (window.PlatformImpl is null || window.IsVisible || WindowCloseCompletion.Get(window) is not null)
                {
                    throw new InvalidOperationException(ReusedWindow);
                }

                completion.Attach(window);
                owned = window;
                owned.Closed += Closed;
                window.Show();
                return window;
            }
            catch
            {
                if (owned is null)
                {
                    await Release();
                }
                else
                {
                    // Hide does not close the window. A veto keeps the scope until a real Closed event.
                    if (release is null)
                    {
                        CloseAfterFailure(owned);
                    }

                    if (release is not null)
                    {
                        await release;
                    }
                }

                throw;
            }

            void Closed(object? sender, EventArgs args) => _ = Release();

            Task Release()
            {
                if (owned is not null)
                {
                    owned.Closed -= Closed;
                }

                return release ??= completion.ReleaseAsync(session, scope);
            }
        }
    }

    internal static void CloseAfterFailure(Window window)
    {
        try
        {
            window.Close();
        }
        catch (Exception closeError)
        {
            System.Diagnostics.Trace.TraceError(closeError.ToString());
        }
    }
}
