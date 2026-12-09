namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Themes.Fluent;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;

public sealed class OverlaySessionTests
{
    [AvaloniaFact]
    public async Task DisposeAsync_WithAttachedHost_ClosesDialogAndRejectsFutureRequests()
    {
        await using var session = new AppShellSession();
        var host = new AppShellOverlayHost { Session = session };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new FluentTheme());
        window.Show();
        try
        {
            var shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var dialog = session.Dialogs.ShowAsync<string, string>("draft", context =>
            {
                shown.SetResult();
                return context.Input;
            });
            await shown.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(host.HasDialog);

            await session.DisposeAsync();

            Assert.False(host.HasDialog);
            Assert.Equal(OverlayDismissal.HostClosed, Assert.IsType<OverlayResult<string>.Closed>(await dialog).Reason);
            var openedAfterDisposal = false;
            var rejected = await session.Dialogs.ShowAsync<string, string>("new", context =>
            {
                openedAfterDisposal = true;
                context.Complete(context.Input);
                return context.Input;
            });
            Assert.Equal(OverlayDismissal.HostClosed, Assert.IsType<OverlayResult<string>.Closed>(rejected).Reason);
            Assert.False(openedAfterDisposal);
        }
        finally
        {
            window.Close();
        }
    }
}
