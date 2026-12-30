namespace AppShell.Avalonia.Tests.Themes;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Themes;

public sealed class IntegrationThemeTests
{
    [AvaloniaFact]
    public async Task NestedControls_UseTheApplicationsImplicitThemes()
    {
        await using var session = new AppShellSession();
        var editor = new TextBox { Text = "Draft" };
        var action = new Button { Content = "Save" };
        var tab = new TabItem { Header = "Editor", Content = new StackPanel { Children = { editor, action } } };
        var tabs = new TabControl { Items = { tab }, SelectedIndex = 0 };
        var section = new ShellSection { Header = "Home", Content = new ContentPage { Content = tabs } };
        var shell = new AppShell { Session = session, Items = { section }, SelectedIndex = 0 };
        var window = new Window { Width = 900, Height = 600 };
        var external = new ShellTheme();
        window.Styles.Add(external);
        Control[] controls = [tabs, tab, editor, action];
        foreach (var control in controls)
        {
            var type = control.GetType();
            var basis = (ControlTheme)window.FindResource(type)!;
            external.Resources[type] = new ControlTheme(type)
            {
                BasedOn = basis, Setters = { new Setter(Control.TagProperty, "external") }
            };
        }

        var uri = new Uri("avares://AppShell.Avalonia/Themes/AppShellTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(uri) { Source = uri });
        window.Content = shell;
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            Assert.Same(section, shell.SelectedSection);
            Assert.True(section.IsAttachedToVisualTree(),
                string.Join(", ", window.GetVisualDescendants().Select(v => v.GetType().Name)));
            Assert.All(controls, control =>
            {
                Assert.True(control.IsAttachedToVisualTree());
                Assert.Equal("external", control.Tag);
            });
            Assert.Null(shell.Tag);
            Assert.Null(shell.ContainerFromIndex(0)!.Tag);
            Assert.Null(shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton").Tag);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SingleInclude_PreservesExternalThemes_AndRendersNavigation(bool externalTheme)
    {
        await using var session = new AppShellSession();
        var page = new ContentPage { Content = new TextBlock { Text = "Page" } };
        var section = new ShellSection { Id = "main", Header = "Main", Content = page };
        var other = new ShellSection { Id = "other", Header = "Other", Content = new ContentPage() };
        var shell = new AppShell
            { Session = session, Items = { section, other }, SelectedIndex = 0, PageTransition = null };
        var window = new Window { Width = 900, Height = 600 };
        var theme = new ShellTheme();
        if (externalTheme)
            window.Styles.Add(theme);
        else
            window.Theme = (ControlTheme)theme.Resources[typeof(Window)]!;
        var types = new[] { typeof(TabControl), typeof(TabItem), typeof(Button), typeof(TextBox), typeof(SplitView) };
        var external = types.ToDictionary(type => type, type => window.FindResource(type));
        var uri = new Uri("avares://AppShell.Avalonia/Themes/AppShellTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(uri) { Source = uri });
        window.Content = new Border { Child = shell };
        try
        {
            window.Show();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            foreach (var type in types)
                window.FindResource(type).Should().BeSameAs(external[type], type.Name);

            window.FindResource(typeof(DrawerPage)).Should().BeOfType<ControlTheme>();
            window.FindResource(typeof(AppShellOverlayHost)).Should().BeOfType<ControlTheme>();
            shell.GetVisualDescendants().OfType<TabItem>().Should().HaveCount(2)
                .And.OnlyContain(tab => tab.Bounds.Width > 0);
            shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_BackButton")
                .Theme.Should().BeSameAs(window.FindResource("AppShell.PageBackButton"));
            page.Bounds.Width.Should().BePositive();

            var more = shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_OverflowButton");
            Assert.NotNull(more.Template);

            shell.NavigationLayouts.Add(new NavigationLayout { Menu = NavigationMenu.Drawer, Placement = Dock.Left });
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle")
                .Template.Should().NotBeNull();
            shell.NavigationMenu = NavigationMenu.Launcher;
            shell.NavigationLayouts.Clear();
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var open = shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_NavigationToggle");
            open.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var search = shell.GetVisualDescendants().OfType<TextBox>().Single();
            Assert.NotNull(search.Template);
            Assert.True(search.Bounds.Height > 0);
            shell.NavigationMenu = NavigationMenu.Radial;
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            var launcher = shell.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_MenuLauncher");
            Assert.NotNull(launcher.Theme);
            Assert.Same(window.FindResource("AppShell.NavigationRadialButton"), launcher.Theme);
            Assert.IsType<ControlTheme>(window.FindResource("AppShell.NavigationRadialFlyout"));
        }
        finally
        {
            window.Close();
        }
    }
}
