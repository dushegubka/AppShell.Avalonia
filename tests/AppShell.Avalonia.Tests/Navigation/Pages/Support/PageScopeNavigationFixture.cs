namespace AppShell.Avalonia.Tests.Navigation.Pages.Support;

using global::Avalonia.Controls;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Lifetimes;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;

internal sealed class PageScopeNavigationFixture : IAsyncDisposable
{
    private readonly Window _window;
    private readonly ShellPageScope? _root;

    public PageScopeNavigationFixture(IServiceProvider? pageServices = null,
        IServiceScopeFactory? pageScopeFactory = null, TimeProvider? timeProvider = null, int maxPending = 64)
    {
        Session = new AppShellSession(timeProvider ?? TimeProvider.System)
        {
            MaxPendingNavigations = maxPending,
            PageServices = pageServices,
            PageScopeFactory = pageScopeFactory
        };
        Section = new ShellSection
        {
            Id = "main",
            Content = new ContentPage { Content = "root" },
            PageTransition = null
        };
        Shell = new AppShell { Session = Session };
        OtherSection = new ShellSection { Id = "other", Content = new ContentPage { Content = "other" } };
        Shell.Items.Add(Section);
        Shell.Items.Add(OtherSection);
        Shell.SelectedIndex = 0;
        Host = new AppShellOverlayHost { Session = Session, Content = Shell };
        _window = new Window { Width = 480, Height = 400, Content = Host };
        _window.Styles.Add(new ShellTheme());
        var overlayTheme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        _window.Resources.MergedDictionaries.Add(new ResourceInclude(overlayTheme) { Source = overlayTheme });
        Host.Theme = _window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>().Which;
        Shell.Theme = _window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
        _window.Show();
        var root = Session.Navigation.GetCurrentPageScopeAsync();
        Dispatcher.UIThread.RunJobs();
        _root = root.GetAwaiter().GetResult();
    }

    public AppShellSession Session { get; }
    public AppShellOverlayHost Host { get; }
    public AppShell Shell { get; }
    public Window Window => _window;
    public ShellSection Section { get; }
    public ShellSection OtherSection { get; }
    public ShellPageScope RootScope => _root!;

    public async ValueTask DisposeAsync()
    {
        _window.Close();
        await Session.DisposeAsync();
    }

    internal static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);
}
