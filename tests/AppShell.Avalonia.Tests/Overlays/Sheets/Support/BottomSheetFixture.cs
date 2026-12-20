namespace AppShell.Avalonia.Tests.Overlays.Sheets.Support;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Platform;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Tests.Platform;

internal sealed class BottomSheetFixture : IAsyncDisposable
{
    public BottomSheetFixture(IInputPane? inputPane = null, IInsetsManager? insets = null)
    {
        Host = new AppShellOverlayHost { Session = Session, Content = Opener };
        Window = inputPane is null ? new Window() : new Window(PlatformFeatureProxy.CreateWindow(inputPane, insets));
        Window.Width = 480;
        Window.Height = 400;
        Window.Content = Host;
        Window.Styles.Add(new ShellTheme());
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        Window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        Host.Theme = Window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
        Window.Show();
    }

    public AppShellOverlayHost Host { get; }
    public AppShellSession Session { get; } = new();
    public Button Opener { get; } = new() { Content = "Filters" };
    public Window Window { get; }
    public DrawerPage Drawer => Host.GetVisualDescendants().OfType<DrawerPage>().Should().ContainSingle().Which;

    public async Task LayoutAsync() =>
        await Dispatcher.UIThread.InvokeAsync(Window.UpdateLayout, DispatcherPriority.Background);

    public async ValueTask DisposeAsync()
    {
        if (Window.IsVisible)
        {
            Window.Close();
        }

        await Session.DisposeAsync();
    }
}
