namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class ShellWindow : IAsyncDisposable
{
    private readonly AsyncServiceScope _scope;

    public ShellWindow(IServiceProvider services)
    {
        _scope = services.CreateAsyncScope();
        Session = _scope.ServiceProvider.GetRequiredService<AppShellSession>();
        Navigation = _scope.ServiceProvider.GetRequiredService<IAppShellViewModelNavigation>();
        Section = new ShellSection
        {
            Id = "main",
            Content = new ContentPage { Content = "root" },
            PageTransition = null
        };
        Shell = new AppShell { Session = Session };
        Shell.Items.Add(Section);
        Window = new Window { Width = 480, Height = 400, Content = Shell };
        Window.Styles.Add(new FluentTheme());
        Shell.Theme = Window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
        Window.Show();
    }

    public AppShellSession Session { get; }
    public IAppShellViewModelNavigation Navigation { get; }
    public ShellSection Section { get; }
    public AppShell Shell { get; }
    public Window Window { get; }

    public async ValueTask DisposeAsync()
    {
        Window.Close();
        await _scope.DisposeAsync();
    }
}
