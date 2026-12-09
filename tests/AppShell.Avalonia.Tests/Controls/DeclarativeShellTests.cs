namespace AppShell.Avalonia.Tests.Controls;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;

public sealed class DeclarativeShellTests
{
    [AvaloniaTheory]
    [InlineData(Key.Right, false)]
    [InlineData(Key.S, false)]
    [InlineData(Key.S, true)]
    public void ShellDeclaredInXaml_SelectsSectionThroughDefaultTheme(Key key, bool useHeaderControl)
    {
        var resources = new Uri("avares://AppShell.Avalonia.Tests/Controls/DeclarativeShell.axaml");
        var declaration = new ResourceInclude(resources) { Source = resources };
        var template = Assert.IsAssignableFrom<IDataTemplate>(declaration.Loaded["DeclarativeShell"]);
        var application = Application.Current!;
        var fluent = new FluentTheme();
        application.Styles.Add(fluent);
        var shell = Assert.IsType<AppShell>(template.Build(null));
        if (useHeaderControl)
        {
            Assert.IsType<ShellSection>(shell.Items[1]).Header = new AccessText { Text = "_Settings" };
        }

        var window = new Window { Width = 480, Height = 400, Content = shell };
        try
        {
            window.Show();
            Assert.Null(shell.Session);
            Assert.Equal(new ShellSectionId("home"), shell.ShellNavigation.Current.Section);
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text =>
                text.IsEffectivelyVisible && text.Text == "Home content");
            Assert.True(Assert.IsAssignableFrom<TabItem>(shell.ContainerFromIndex(0)).Focus(NavigationMethod.Tab));

            if (key == Key.S)
            {
                window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
                window.KeyPress(Key.S, RawInputModifiers.Alt, PhysicalKey.S, "s");
                window.KeyRelease(Key.S, RawInputModifiers.Alt, PhysicalKey.S, "s");
                window.KeyRelease(Key.LeftAlt, RawInputModifiers.None, PhysicalKey.AltLeft, null);
            }
            else
            {
                window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            }

            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Equal(new ShellSectionId("settings"), shell.ShellNavigation.Current.Section);
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text =>
                text.IsEffectivelyVisible && text.Text == "Settings content");
            var tab = Assert.IsAssignableFrom<TabItem>(shell.ContainerFromIndex(1));
            Assert.True(tab.IsFocused);
            var tabPeer = ControlAutomationPeer.CreatePeerForElement(tab);
            Assert.Equal("Settings", tabPeer.GetName());
            Assert.Contains(tab.GetVisualDescendants().OfType<TextBlock>(), text =>
                text.IsEffectivelyVisible && text.Text == "Beta");

            var selected = Assert.IsType<ShellSection>(shell.SelectedSection);
            AutomationProperties.SetName(selected, "Application settings");
            Assert.Equal("Application settings", tabPeer.GetName());
        }
        finally
        {
            window.Close();
            application.Styles.Remove(fluent);
        }
    }
}
