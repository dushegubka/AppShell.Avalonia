namespace AppShell.Avalonia.Tests.Overlays.Toasts.Plans;

using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Plans.Support;

public sealed class ToastWorkerLifetimeTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(10);

    [AvaloniaFact]
    public async Task Close_SlowPolicyIsCancelling_ReleasesHostBeforeWorkerReturns()
    {
        // Arrange
        var probe = new CollectionProbe();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        var policy = CreatePolicy(release, started, cancelled, finished);

        // Act
        try
        {
            await CloseDuringDecisionAsync(probe, policy, started.Task).WaitAsync(_timeout);
            await cancelled.Task.WaitAsync(_timeout);

            // Assert
            finished.Task.IsCompleted.Should().BeFalse();
            await probe.VerifyReleasedAsync();
        }
        finally
        {
            release.Set();
            if (started.Task.IsCompleted)
            {
                await finished.Task.WaitAsync(_timeout);
            }
        }
    }

    private static IToastPlanPolicy CreatePolicy(ManualResetEventSlim release, TaskCompletionSource started,
        TaskCompletionSource cancelled, TaskCompletionSource finished)
    {
        // Only the synchronous worker waits here. The UI can dispose the window independently.
        return ToastStackPolicies.Custom(execution: ToastStackExecution.Background,
            decide: (snapshot, token) =>
            {
                using var registration = token.Register(() => cancelled.TrySetResult());
                started.TrySetResult();
                try
                {
                    if (!release.Wait(_timeout))
                    {
                        throw new TimeoutException();
                    }

                    return new ToastStackPlan([snapshot.Items.Single().Id], []);
                }
                finally
                {
                    finished.TrySetResult();
                }
            });
    }

    private static async Task CloseDuringDecisionAsync(CollectionProbe probe, IToastPlanPolicy policy, Task started)
    {
        await using var fixture = new LifetimeWindow();
        fixture.Host.ToastStackPolicy = policy;
        var notice = new ToastPresentationPolicyNotice("draft", Muted: false);
        var result =
            fixture.Session.Toasts.ShowAsync<ToastPresentationPolicyNotice, bool>(notice,
                static context => context.Input);
        await started.WaitAsync(_timeout);
        probe.Watch(notice);
        probe.Watch(fixture.Host);
        probe.Watch(fixture.Session);
        fixture.Window.Close();
        (await result.WaitAsync(_timeout)).Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.HostClosed));
    }
}
