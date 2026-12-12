namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class OverlayIsolationTests
{
    [AvaloniaFact]
    public async Task ClosingOneWindow_LeavesOtherWindowDialogAndToastPending()
    {
        await using var firstSession = new AppShellSession();
        await using var secondSession = new AppShellSession();
        var firstHost = new AppShellOverlayHost { Session = firstSession };
        var secondHost = new AppShellOverlayHost { Session = secondSession };
        var firstWindow = new Window { Content = firstHost };
        var secondWindow = new Window { Content = secondHost };
        firstWindow.Show();
        secondWindow.Show();
        try
        {
            var firstDialog = firstSession.Dialogs.ShowAsync<string, string>("first dialog", static context => context.Input);
            var secondDialog = secondSession.Dialogs.ShowAsync<string, string>("second dialog", static context => context.Input);
            var firstToast = firstSession.Toasts.ShowAsync<string, string>("first toast", static context => context.Input);
            var secondToast = secondSession.Toasts.ShowAsync<string, string>("second toast", static context => context.Input);
            await Dispatcher.UIThread.InvokeAsync(static () => { }, DispatcherPriority.Background);

            Assert.Equal("first dialog", firstHost.Dialog?.Content);
            Assert.Equal("second dialog", secondHost.Dialog?.Content);
            Assert.Equal("first toast", Assert.Single(firstHost.Toasts).Content);
            Assert.Equal("second toast", Assert.Single(secondHost.Toasts).Content);

            firstWindow.Close();
            Assert.Equal(OverlayDismissal.HostClosed, Assert.IsType<OverlayResult<string>.Closed>(
                await firstDialog.WaitAsync(TimeSpan.FromSeconds(5))).Reason);
            Assert.Equal(OverlayDismissal.HostClosed, Assert.IsType<OverlayResult<string>.Closed>(
                await firstToast.WaitAsync(TimeSpan.FromSeconds(5))).Reason);
            Assert.Equal("second dialog", secondHost.Dialog?.Content);
            Assert.Equal("second toast", Assert.Single(secondHost.Toasts).Content);
            Assert.False(secondDialog.IsCompleted);
            Assert.False(secondToast.IsCompleted);

            secondHost.Dialog!.DismissCommand.Execute(null);
            secondHost.Toasts[0].DismissCommand.Execute(null);
            Assert.Equal(OverlayDismissal.Dismissed, Assert.IsType<OverlayResult<string>.Closed>(
                await secondDialog.WaitAsync(TimeSpan.FromSeconds(5))).Reason);
            Assert.Equal(OverlayDismissal.Dismissed, Assert.IsType<OverlayResult<string>.Closed>(
                await secondToast.WaitAsync(TimeSpan.FromSeconds(5))).Reason);
        }
        finally
        {
            if (firstWindow.IsVisible)
            {
                firstWindow.Close();
            }

            secondWindow.Close();
        }
    }
}
