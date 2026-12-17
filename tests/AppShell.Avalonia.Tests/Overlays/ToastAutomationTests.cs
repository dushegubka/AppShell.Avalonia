namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class ToastAutomationTests
{
    [AvaloniaFact]
    public async Task CustomLiveToastList_AnnouncesNewToastWithoutModifyingOtherLiveRegion()
    {
        await using var session = new AppShellSession();
        var host = new AppShellOverlayHost { Session = session };
        var unrelated = new ItemsControl();
        var toasts = new ItemsControl { Name = "MyNotifications", ItemsSource = host.Toasts };
        AutomationProperties.SetLiveSetting(toasts, AutomationLiveSetting.Polite);
        AutomationProperties.SetLiveSetting(unrelated, AutomationLiveSetting.Polite);
        AutomationProperties.SetName(unrelated, "Unrelated");
        host.Template = new FuncControlTemplate<AppShellOverlayHost>((_, _) =>
            new StackPanel { Children = { unrelated, toasts } });
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        window.Show();
        try
        {
            var peer = ControlAutomationPeer.CreatePeerForElement(toasts);
            var announcements = new List<string?>();
            peer.PropertyChanged += (_, args) =>
            {
                if (args.Property == AutomationElementIdentifiers.NameProperty)
                {
                    announcements.Add(args.NewValue as string);
                }
            };

            var pending = session.Toasts.ShowAsync<string, string>("Draft saved", static context => context.Input);
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout, DispatcherPriority.Background);

            Assert.Equal("Draft saved", peer.GetName());
            Assert.Equal("Draft saved", Assert.Single(announcements));
            Assert.Equal("Unrelated", AutomationProperties.GetName(unrelated));
            Assert.Single(host.Toasts).DismissCommand.Execute(null);
            var closed = Assert.IsType<OverlayResult<string>.Closed>(await pending.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.Equal(OverlayDismissal.Dismissed, closed.Reason);
        }
        finally
        {
            window.Close();
        }
    }
}
