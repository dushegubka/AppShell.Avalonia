namespace AppShell.Avalonia.Tests.Controls;

using global::Avalonia.Controls;
using global::Avalonia;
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
    [AvaloniaFact]
    public void ShellDeclaredInXaml_UsesDefaultThemeAndSession()
    {
        var resources = new Uri("avares://AppShell.Avalonia.Tests/Controls/DeclarativeShell.axaml");
        var declaration = new ResourceInclude(resources) { Source = resources };
        var template = Assert.IsAssignableFrom<IDataTemplate>(declaration.Loaded["DeclarativeShell"]);
        var application = Application.Current!;
        var fluent = new FluentTheme();
        application.Styles.Add(fluent);
        var shell = Assert.IsType<AppShell>(template.Build(null));
        var window = new Window { Width = 480, Height = 400, Content = shell };
        try
        {
            window.Show();
            Assert.Null(shell.Session);
            Assert.Equal(new ShellSectionId("home"), shell.ShellNavigation.Current.Section);
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text =>
                text.IsEffectivelyVisible && text.Text == "Home content");
            Assert.True(Assert.IsAssignableFrom<TabItem>(shell.ContainerFromIndex(0)).Focus(NavigationMethod.Tab));

            window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Equal(new ShellSectionId("settings"), shell.ShellNavigation.Current.Section);
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text =>
                text.IsEffectivelyVisible && text.Text == "Settings content");
        }
        finally
        {
            window.Close();
            application.Styles.Remove(fluent);
        }
    }
}
