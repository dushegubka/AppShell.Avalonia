namespace AppShell.Avalonia.Tests.Controls;

using System.Collections.ObjectModel;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

public sealed class SelectionAutomationTests
{
    [AvaloniaFact]
    public void TabAutomation_ExposesCurrentSelectionAndSelectionContainer()
    {
        var documents = new ShellSection { Id = "documents", Header = "Documents" };
        var settings = new ShellSection { Id = "settings", Header = "Settings" };
        var deferred = new ShellSection { Id = "deferred", Header = "Deferred" };
        var items = new ObservableCollection<ShellSection> { documents, settings };
        var shell = new AppShell { ItemsSource = items, ActiveItem = documents };
        var window = new Window { Width = 480, Height = 400, Content = shell };
        window.Styles.Add(new ShellTheme());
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

            var tab = Assert.IsAssignableFrom<TabItem>(shell.ContainerFromIndex(1));
            var item = Assert.IsAssignableFrom<ISelectionItemProvider>(ControlAutomationPeer.CreatePeerForElement(tab));
            Assert.Same(selection, item.SelectionContainer);
            Assert.Throws<InvalidOperationException>(item.AddToSelection);
            Assert.Same(documents, shell.ActiveItem);
            shell.ActiveItem = deferred;
            item.Select();
            items.Add(deferred);

            Assert.Same(settings, shell.ActiveItem);
            Assert.Equal("Settings", Assert.Single(selection.GetSelection()).GetName());
            Assert.Throws<InvalidOperationException>(item.RemoveFromSelection);
            Assert.Same(settings, shell.ActiveItem);
        }
        finally
        {
            window.Close();
        }
    }
}
