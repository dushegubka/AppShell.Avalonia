namespace AppShell.Avalonia.Tests.Controls.Sections.Support;

using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class SectionActivationFixture : IAsyncDisposable
{
    public SectionActivationFixture(params ShellSection[] sections)
    {
        Shell = new AppShell { Session = Session };
        foreach (var section in sections)
        {
            Shell.Items.Add(section);
        }

        Shell.SelectedIndex = 0;
        Window = new Window { Width = 480, Height = 400, Content = Shell };
        Window.Styles.Add(new ShellTheme());
        Shell.Theme = Window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
        Window.Show();
    }

    public AppShellSession Session { get; } = new();
    public AppShell Shell { get; }
    public Window Window { get; }

    public async ValueTask DisposeAsync()
    {
        Window.Close();
        await Session.DisposeAsync();
    }

    internal static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    internal static ShellSection EagerSection() => new()
    {
        Id = "main",
        Header = "Main",
        Content = new ContentPage { Content = "main root" },
        PageTransition = null
    };
}
