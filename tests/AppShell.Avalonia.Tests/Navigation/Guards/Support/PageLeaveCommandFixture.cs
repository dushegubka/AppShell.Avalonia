namespace AppShell.Avalonia.Tests.Navigation.Guards.Support;

using System.Windows.Input;
using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class PageLeaveCommandFixture : IAsyncDisposable
{
    public PageLeaveCommandFixture(ICommand command)
    {
        Editor = new GuardedPage { LeaveCommand = command };
        Section = new ShellSection { Id = "docs", Content = Root };
        Other = new ShellSection { Id = "other", Content = new ContentPage() };
        Shell = new AppShell { Session = Session };
        Shell.Items.Add(Section);
        Shell.Items.Add(Other);
        Window = new Window { Width = 480, Height = 400, Content = Shell };
        Window.Styles.Add(new ShellTheme());
        Shell.Theme = Window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
        Window.Show();
        Section.PageTransition = null;
    }

    public GuardedPage Editor { get; }
    public ContentPage Root { get; } = new() { Content = "Root" };
    public ShellSection Section { get; }
    public ShellSection Other { get; }
    public AppShell Shell { get; }
    public AppShellSession Session { get; } = new();
    public Window Window { get; }

    public async ValueTask DisposeAsync()
    {
        if (Window.IsVisible)
        {
            Window.Close();
        }

        await Session.DisposeAsync();
    }
}
