namespace AppShell.Avalonia.Tests.Lifetimes;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;

internal sealed class LifetimeWindow : IAsyncDisposable
{
    private readonly FluentTheme _theme = new();

    public LifetimeWindow()
    {
        Shell = new AppShell { Session = Session, PageTransition = null };
        Shell.Items.Add(Section);
        Shell.SelectedIndex = 0;
        Host = new AppShellOverlayHost { Session = Session, Content = Shell };
        var overlays = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        Window.Resources.MergedDictionaries.Add(new ResourceInclude(overlays) { Source = overlays });
        Window.Content = Host;

        // A per-window FluentTheme retains even an empty Window in Avalonia 12.2.1 Headless.
        var app = Application.Current!;
        app.Styles.Add(_theme);
        try
        {
            Shell.Theme = app.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
            Host.Theme = Window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
            Window.Show();
            Window.UpdateLayout();
        }
        catch
        {
            app.Styles.Remove(_theme);
            throw;
        }
    }

    public Window Window { get; } = new() { Width = 480, Height = 400 };
    public AppShellSession Session { get; } = new();
    public AppShell Shell { get; }
    public AppShellOverlayHost Host { get; }
    public ShellSection Section { get; } = new() { Content = new ContentPage(), PageTransition = null };

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (Window.IsVisible)
            {
                Window.Close();
            }

            await Session.DisposeAsync();
        }
        finally
        {
            Application.Current!.Styles.Remove(_theme);
        }
    }
}
