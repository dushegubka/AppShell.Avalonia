namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;

public sealed class DialogAutomationTests
{
    [AvaloniaFact]
    public async Task DefaultDialog_ExposesNamedAutomationPane()
    {
        await using var session = new AppShellSession();
        var host = new AppShellOverlayHost { Session = session };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        host.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(AppShellOverlayHost)));
        window.Show();
        try
        {
            var pending = session.Dialogs.ShowAsync<string, string>("Draft", context => context.Input);
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);
            Assert.NotNull(host.Dialog);
            var presenter = Assert.Single(window.GetVisualDescendants().OfType<ContentPresenter>(),
                control => ReferenceEquals(control.Content, host.Dialog));
            var peer = ControlAutomationPeer.CreatePeerForElement(presenter);

            Assert.True(peer.IsControlElement());
            Assert.Equal(AutomationControlType.Pane, peer.GetAutomationControlType());
            Assert.Equal("Dialog", peer.GetName());

            host.Dialog.DismissCommand.Execute(null);
            await pending.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(presenter.IsEffectivelyVisible);
        }
        finally
        {
            window.Close();
        }
    }
}
