namespace AppShell.Avalonia.Tests.Controls;

using global::Avalonia.Controls;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class NavigationVisibilityFixture : IAsyncDisposable
{
    internal NavigationVisibilityFixture()
    {
        var uri = new Uri("avares://AppShell.Avalonia.Tests/Controls/NavigationVisibility.axaml");
        Window.Resources.MergedDictionaries.Add(new ResourceInclude(uri) { Source = uri });
        Window.Theme = (ControlTheme)Window.Resources[typeof(Window)]!;
        Shell = new AppShell { Session = Session, SelectedIndex = 0 };
        Shell.Items.Add(Section);
        Shell.Items.Add(new ShellSection
            { Id = "other", Header = "Other", Content = new ContentPage(), PageTransition = null });
        Window.Content = Shell;
        Window.Show();
        Window.UpdateLayout();
    }

    internal AppShellSession Session { get; } = new();
    internal Window Window { get; } = new() { Width = 480, Height = 400 };
    internal AppShell Shell { get; }

    internal ShellSection Section { get; } = new()
    {
        Id = "main",
        Header = "Main",
        Content = new ContentPage(),
        PageTransition = null
    };

    public async ValueTask DisposeAsync()
    {
        Window.Close();
        await Session.DisposeAsync();
    }
}
