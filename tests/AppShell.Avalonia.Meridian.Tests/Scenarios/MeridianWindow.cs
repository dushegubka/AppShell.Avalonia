namespace AppShell.Avalonia.Meridian.Tests.Scenarios;

using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Meridian.Views;
using global::AppShell.Avalonia.Meridian.ViewModels;
using global::AppShell.Avalonia.Navigation.Contracts;
using Microsoft.Extensions.DependencyInjection;

internal sealed class MeridianWindow : IAsyncDisposable
{
    private readonly AsyncServiceScope _scope;

    public MeridianWindow(ServiceProvider services, double width = 1480, double height = 948)
    {
        _scope = services.CreateAsyncScope();
        Window = _scope.ServiceProvider.GetRequiredService<MainWindow>();
        Model = _scope.ServiceProvider.GetRequiredService<WorkspaceViewModel>();
        Navigation = _scope.ServiceProvider.GetRequiredService<INavigator>();
        Window.Width = width;
        Window.Height = height;
        Window.Show();
        Dispatcher.UIThread.RunJobs();
    }

    public MainWindow Window { get; }
    public WorkspaceViewModel Model { get; }
    public INavigator Navigation { get; }

    public async Task<T> VisibleAsync<T>() where T : class
    {
        for (var pass = 0; pass < 60; pass++)
        {
            await Dispatcher.UIThread.InvokeAsync(Window.UpdateLayout, DispatcherPriority.Background);
            var active = Window.GetVisualDescendants().OfType<Control>()
                .Where(control => control.IsEffectivelyVisible)
                .Select(control => control.DataContext).OfType<T>().FirstOrDefault();
            if (active is not null)
            {
                return active;
            }
        }

        throw new InvalidOperationException(typeof(T).Name);
    }

    public async ValueTask DisposeAsync()
    {
        Window.Close();
        await _scope.DisposeAsync();
    }
}
