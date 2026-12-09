namespace AppShell.Avalonia.Tests.Controls;

using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::AppShell.Avalonia.Controls;

public sealed class SelectionAutomationTests
{
    [AvaloniaFact]
    public void TabAutomation_ExposesCurrentSelectionAndSelectionContainer()
    {
        var documents = new ShellSection { Id = "documents", Header = "Documents" };
        var settings = new ShellSection { Id = "settings", Header = "Settings" };
        var shell = new AppShell { ItemsSource = new[] { documents, settings }, ActiveItem = documents };
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new FluentTheme());
        shell.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(TabControl)));
        window.Show();
        try
        {
            var peer = ControlAutomationPeer.CreatePeerForElement(shell);
            Assert.Equal(AutomationControlType.Tab, peer.GetAutomationControlType());
            var selection = Assert.IsAssignableFrom<ISelectionProvider>(peer);
            Assert.True(selection.IsSelectionRequired);
            Assert.False(selection.CanSelectMultiple);
            Assert.Equal("Documents", Assert.Single(selection.GetSelection()).GetName());

            var tab = Assert.IsType<TabItem>(shell.ContainerFromIndex(1));
            var item = Assert.IsAssignableFrom<ISelectionItemProvider>(ControlAutomationPeer.CreatePeerForElement(tab));
            Assert.Same(selection, item.SelectionContainer);
            item.Select();

            Assert.Same(settings, shell.ActiveItem);
            Assert.Equal("Settings", Assert.Single(selection.GetSelection()).GetName());
        }
        finally
        {
            window.Close();
        }
    }
}
