namespace AppShell.Avalonia.Tests.Controls.Sections.Support;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class SectionAttachmentFixture : IAsyncDisposable
{
    private readonly ShellTheme _theme = new();

    internal SectionAttachmentFixture()
    {
        Shell = new AppShell { Session = Session, IsAdaptive = false, PageTransition = null };
        Shell.Items.Add(Section);
        Shell.Items.Add(OtherSection);
        Shell.SelectedIndex = 0;
        Window = new Window { Width = 480, Height = 680, Content = Shell };
        var styles = Application.Current!.Styles;
        styles.Add(_theme);
        try
        {
            Shell.Theme = Application.Current.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
            Window.Show();
            Window.UpdateLayout();
        }
        catch
        {
            styles.Remove(_theme);
            throw;
        }
    }

    public AppShellSession Session { get; } = new();
    public AppShell Shell { get; }
    public Window Window { get; }

    public ShellSection Section { get; } = new()
    {
        Id = "main",
        Header = "Inbox",
        Content = new ContentPage { Header = "Inbox", Content = new TextBlock { Text = "Inbox" } },
        PageTransition = null
    };

    public ShellSection OtherSection { get; } = new()
    {
        Id = "other",
        Header = "Other",
        Content = new ContentPage { Header = "Other", Content = new TextBlock { Text = "Other" } },
        PageTransition = null
    };

    internal static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public async ValueTask DisposeAsync()
    {
        Window.Close();
        Application.Current!.Styles.Remove(_theme);
        await Session.DisposeAsync();
    }
}
