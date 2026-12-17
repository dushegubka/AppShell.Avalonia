namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Themes;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class OverlaySessionTests
{
    [AvaloniaFact]
    public async Task CancellingQueuedDialog_LeavesActiveDialogAndPreservesNullResult()
    {
        await using var session = new AppShellSession();
        using var cancellation = new CancellationTokenSource();
        var (host, window) = OpenHost(session);
        try
        {
            var ready = new TaskCompletionSource<OverlayContext<string, string?>>(TaskCreationOptions.RunContinuationsAsynchronously);
            var active = session.Dialogs.ShowAsync<string, string?>("active", context =>
            {
                ready.SetResult(context);
                return context.Input;
            });
            var firstContext = await ready.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal("active", host.Dialog?.Content);

            var queuedReady = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var queued = session.Dialogs.ShowAsync<string, string>("queued", context =>
            {
                queuedReady.SetResult();
                return context.Input;
            }, cancellation.Token);
            await queuedReady.Task.WaitAsync(TimeSpan.FromSeconds(5));

            cancellation.Cancel();
            var cancelled = await queued.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(OverlayDismissal.Cancelled, Assert.IsType<OverlayResult<string>.Closed>(cancelled).Reason);
            Assert.Equal("active", host.Dialog?.Content);
            Assert.False(active.IsCompleted);

            firstContext.Complete(null);
            firstContext.Cancel();
            var result = await active.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Null(Assert.IsType<OverlayResult<string?>.Completed>(result).Value);
            Assert.Null(host.Dialog);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task ShowAsync_WhenFactoryCancelsFromWorker_DoesNotPresentDialog()
    {
        await using var session = new AppShellSession();
        using var cancellation = new CancellationTokenSource();
        var (host, window) = OpenHost(session);
        var presented = false;
        host.PropertyChanged += (_, change) =>
        {
            if (change.Property == AppShellOverlayHost.DialogProperty && host.Dialog is not null)
            {
                presented = true;
            }
        };
        try
        {
            var result = await session.Dialogs.ShowAsync<string, string>("draft", context =>
            {
                var worker = new Thread(cancellation.Cancel);
                worker.Start();
                Assert.True(worker.Join(TimeSpan.FromSeconds(5)));
                return context.Input;
            }, cancellation.Token);

            Assert.Equal(OverlayDismissal.Cancelled, Assert.IsType<OverlayResult<string>.Closed>(result).Reason);
            Assert.False(presented);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task DisposeAsync_WithAttachedHost_ClosesDialogAndRejectsFutureRequests()
    {
        await using var session = new AppShellSession();
        var (host, window) = OpenHost(session);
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

    private static (AppShellOverlayHost Host, Window Window) OpenHost(AppShellSession session)
    {
        var host = new AppShellOverlayHost { Session = session };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        window.Show();
        return (host, window);
    }
}
