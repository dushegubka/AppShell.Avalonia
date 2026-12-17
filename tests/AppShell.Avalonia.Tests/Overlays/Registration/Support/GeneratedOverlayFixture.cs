namespace AppShell.Avalonia.Tests.Overlays.Registration.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Popups;

internal sealed class GeneratedOverlayFixture : IAsyncDisposable
{
    private readonly AsyncServiceScope _scope;
    private readonly Window _window;

    public GeneratedOverlayFixture(IServiceProvider services, bool withNavigation = false)
    {
        _scope = services.CreateAsyncScope();
        Session = _scope.ServiceProvider.GetRequiredService<AppShellSession>();
        var anchor = new Button
            { Content = "Anchor", HorizontalAlignment = global::Avalonia.Layout.HorizontalAlignment.Left };
        AppShellOverlayHost.SetPopupAnchor(anchor, Anchor.Value);
        Host = new AppShellOverlayHost { Session = Session, Content = anchor };
        _window = new Window { Width = 480, Height = 400, Content = Host };
        _window.Styles.Add(new ShellTheme());
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        _window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        Host.Theme = Assert.IsType<ControlTheme>(_window.FindResource(typeof(AppShellOverlayHost)));
        if (withNavigation)
        {
            var shell = new AppShell { Session = Session };
            shell.Items.Add(new ShellSection
                { Content = new ContentPage { Content = anchor }, PageTransition = null });
            shell.Theme = Assert.IsType<ControlTheme>(_window.FindResource(typeof(TabControl)));
            Host.Content = shell;
        }

        _window.Show();
        _window.UpdateLayout();
    }

    public ShellDeepLinks Links => _scope.ServiceProvider.GetRequiredService<ShellDeepLinks>();
    public AppShellOverlayHost Host { get; }
    public Window Window => _window;
    public AppShellSession Session { get; }
    public PopupAnchorId Anchor { get; } = new("test-picker");

    public async Task LayoutAsync() =>
        await Dispatcher.UIThread.InvokeAsync(_window.UpdateLayout, DispatcherPriority.Background);

    public async ValueTask DisposeAsync()
    {
        _window.Close();
        await _scope.DisposeAsync();
    }
}
