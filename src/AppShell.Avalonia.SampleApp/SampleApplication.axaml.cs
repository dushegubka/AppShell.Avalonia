namespace AppShell.Avalonia.SampleApp;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;

public sealed partial class SampleApplication : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = new ServiceCollection()
                .AddScoped<AppShellSession>()
                .AddScoped<IAppShellNavigation>(provider => provider.GetRequiredService<AppShellSession>().Navigation)
                .AddScoped<SampleNavigationViewModel>()
                .BuildServiceProvider(validateScopes: true);
            var scope = services.CreateAsyncScope();
            var session = scope.ServiceProvider.GetRequiredService<AppShellSession>();
            var window = new SampleWindow(session,
                scope.ServiceProvider.GetRequiredService<SampleNavigationViewModel>());
            desktop.MainWindow = window;
            var closing = false;
            var readyToClose = false;
            window.Closing += async (_, args) =>
            {
                if (readyToClose)
                {
                    return;
                }

                args.Cancel = true;
                if (closing)
                {
                    return;
                }

                closing = true;
                window.Content = null;
                try
                {
                    await session.DisposeAsync();
                    await scope.DisposeAsync();
                    await services.DisposeAsync();
                }
                finally
                {
                    readyToClose = true;
                    window.Close();
                }
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
