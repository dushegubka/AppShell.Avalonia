namespace AppShell.Avalonia.Tests.Overlays.Dismissal;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Lifetimes;

public sealed class DismissalRetentionTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(8);

    [AvaloniaFact]
    public async Task Close_SavedDismissalRequest_CannotConfirmAgainOrRetainTheForm()
    {
        // Arrange
        var probe = new CollectionProbe();

        // Act
        var retained = await DismissAndSaveRequestAsync(probe).WaitAsync(_timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        (await retained.ConfirmAsync("Retry?").WaitAsync(_timeout)).Should().BeFalse();
    }

    private static async Task<OverlayDismissRequest> DismissAndSaveRequestAsync(CollectionProbe probe)
    {
        await using var fixture = new LifetimeWindow();
        var shown = new TaskCompletionSource<OverlayContext<int, int>>(TaskCreationOptions
            .RunContinuationsAsynchronously);
        OverlayDismissRequest? retained = null;
        var dialog = fixture.Session.Dialogs.ShowAsync<int, int>(1, context =>
        {
            var form = new TextBox();
            probe.Watch(form);
            context.Dismissal!.CanDismissAsync = request =>
            {
                retained = request;
                return ValueTask.FromResult(true);
            };
            shown.SetResult(context);
            return form;
        });
        (await shown.Task.WaitAsync(_timeout)).Cancel();
        (await dialog.WaitAsync(_timeout)).Should().Be(new OverlayResult<int>.Closed(OverlayDismissal.Cancelled));
        probe.Watch(fixture.Host);
        probe.Watch(fixture.Window);
        return retained.Should().BeOfType<OverlayDismissRequest>().Which;
    }

    [AvaloniaFact]
    public async Task Close_PendingDismissal_ReleasesTheWindowBeforeTheDecisionReturns()
    {
        // Arrange
        var probe = new CollectionProbe();
        var answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        try
        {
            await CloseWhileCheckingAsync(probe, answer.Task).WaitAsync(_timeout);

            // Assert
            answer.Task.IsCompleted.Should().BeFalse();
            await probe.VerifyReleasedAsync();
        }
        finally
        {
            answer.TrySetResult(true);
        }
    }

    private static async Task CloseWhileCheckingAsync(CollectionProbe probe, Task<bool> answer)
    {
        await using var fixture = new LifetimeWindow();
        var shown = new TaskCompletionSource<OverlayContext<int, int>>(TaskCreationOptions
            .RunContinuationsAsynchronously);
        var checking = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var dialog = fixture.Session.Dialogs.ShowAsync<int, int>(1, context =>
        {
            var form = new TextBox();
            probe.Watch(form);
            context.Dismissal!.CanDismissAsync = request =>
            {
                checking.TrySetResult(request.CancellationToken);
                return new ValueTask<bool>(answer);
            };
            shown.SetResult(context);
            return form;
        });
        (await shown.Task.WaitAsync(_timeout)).Cancel();
        var token = await checking.Task.WaitAsync(_timeout);
        probe.Watch(fixture.Host);
        probe.Watch(fixture.Window);
        fixture.Window.Close();
        (await dialog.WaitAsync(_timeout)).Should().Be(new OverlayResult<int>.Closed(OverlayDismissal.HostClosed));
        token.IsCancellationRequested.Should().BeTrue();
    }
}
