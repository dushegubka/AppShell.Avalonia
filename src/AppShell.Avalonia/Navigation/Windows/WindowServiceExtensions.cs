namespace AppShell.Avalonia.Navigation.Windows;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Session;

public static class WindowServiceExtensions
{
    internal const string ReusedWindow = "The window factory must return a new window.";

    private static readonly AttachedProperty<bool> _openedProperty =
        AvaloniaProperty.RegisterAttached<Window, bool>("HasShellScope", typeof(WindowServiceExtensions));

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
            Task? release = null;
            try
            {
                var provider = scope.ServiceProvider;
                session = provider.GetRequiredService<AppShellSession>();
                provider.GetKeyedService<WindowSessionOptions>(typeof(TWindow))?.Apply(session);
                var window = provider.GetRequiredService<TWindow>();
                if (window.PlatformImpl is null || window.IsVisible || window.GetValue(_openedProperty))
                {
                    throw new InvalidOperationException(ReusedWindow);
                }

                window.SetValue(_openedProperty, true);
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

                return release ??= ReleaseScopeAsync(session, scope);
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

    private static async Task ReleaseScopeAsync(AppShellSession? session, AsyncServiceScope scope)
    {
        try
        {
            try
            {
                if (session is not null)
                {
                    await session.DisposeAsync().ConfigureAwait(false);
                }
            }
            finally
            {
                await scope.DisposeAsync().ConfigureAwait(false);
            }
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
        }
    }
}
