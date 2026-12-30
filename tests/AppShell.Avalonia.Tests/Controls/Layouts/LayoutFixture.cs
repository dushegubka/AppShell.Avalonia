namespace AppShell.Avalonia.Tests.Controls.Layouts;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Themes;

internal sealed class LayoutFixture : IAsyncDisposable
{
    private readonly ShellTheme _theme = new();
    private readonly Border _viewport;

    internal LayoutFixture(bool addTheme = true)
    {
        if (addTheme)
        {
            Application.Current!.Styles.Add(_theme);
        }

        Shell = new AppShell { Session = Session, PageTransition = null };
        Shell.Items.Add(Main);
        Shell.Items.Add(Other);
        Shell.SelectedIndex = 0;
        _viewport = new Border { Child = Shell };
        Window = new Window { Width = 1400, Height = 580 };
        var uri = new Uri("avares://AppShell.Avalonia/Themes/AppShellTheme.axaml");
        Window.Resources.MergedDictionaries.Add(new ResourceInclude(uri) { Source = uri });
        Window.Content = _viewport;
    }

    internal AppShell Shell { get; }
    internal Window Window { get; }
    internal AppShellSession Session { get; } = new();

    internal ShellSection Main { get; } = new()
    {
        Id = "mail", Header = "Mail", Icon = "M", PageTransition = null, Content = new ContentPage()
    };

    internal ShellSection Other { get; } = new()
    {
        Id = "team", Header = "Team", Icon = "T", PageTransition = null, Content = new ContentPage()
    };

    internal Button RailToggle => Shell.GetVisualDescendants().OfType<Button>()
        .Single(button => button.Name == "PART_RailToggle" && button.IsEffectivelyVisible);

    internal void DisableRailTransitions()
    {
        // Geometry assertions need the final bounds without advancing the headless animation clock.
        var split = RailToggle.GetVisualAncestors().OfType<SplitView>().First();
        foreach (var visual in split.GetVisualDescendants().OfType<Control>())
        {
            if (visual.TemplatedParent == split)
            {
                visual.Transitions = null;
            }
        }
    }

    internal void Resize(double width)
    {
        _viewport.Width = width;
        if (!Window.IsVisible)
        {
            Window.Show();
        }

        Dispatcher.UIThread.RunJobs();
        Window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        Window.UpdateLayout();
    }

    public async ValueTask DisposeAsync()
    {
        Window.Close();
        Application.Current!.Styles.Remove(_theme);
        await Session.DisposeAsync();
    }
}
