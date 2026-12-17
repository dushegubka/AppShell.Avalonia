namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Themes;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class PopupAnchorTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OpenPopup_WhenAnchorBecomesDisabled_ClosesWithAnchorUnavailable(bool disableParent)
    {
        await using var session = new AppShellSession();
        var anchor = new Button { Content = "Anchor" };
        var parent = new Border { Child = anchor };
        var host = new AppShellOverlayHost
        {
            Session = session,
            Template = new FuncControlTemplate<AppShellOverlayHost>((_, _) => parent)
        };
        var key = new PopupAnchorId("editor");
        AppShellOverlayHost.SetPopupAnchor(anchor, key);
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        window.Show();
        try
        {
            var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var popup = session.Popups.ShowAsync<string, string>(key, "Draft", context =>
            {
                ready.SetResult();
                return new TextBlock { Text = context.Input };
            });
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Dispatcher.UIThread.InvokeAsync(window.UpdateLayout);
            Assert.False(popup.IsCompleted);
            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text =>
                text.IsEffectivelyVisible && text.Text == "Draft");

            Control disabled = disableParent ? parent : anchor;
            disabled.IsEnabled = false;

            var result = await popup.WaitAsync(TimeSpan.FromSeconds(1));
            Assert.Equal(OverlayDismissal.AnchorUnavailable,
                Assert.IsType<OverlayResult<string>.Closed>(result).Reason);
            Assert.DoesNotContain(window.GetVisualDescendants().OfType<TextBlock>(), text =>
                text.IsEffectivelyVisible && text.Text == "Draft");
        }
        finally
        {
            window.Close();
        }
    }
}
