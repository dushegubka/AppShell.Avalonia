namespace AppShell.Avalonia.Tests.Overlays.Toasts.Plans;

using System.Collections.Specialized;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Plans.Support;

public sealed class BackgroundToastPolicyTests
{
    [AvaloniaFact]
    public async Task BackgroundPolicy_OrdinaryToastAppearsWhilePolicyIsStillRunning()
    {
        // Arrange
        await using var fixture = new ToastPresentationPolicyFixture();
        var started =
            new TaskCompletionSource<(bool IsUiThread, object? Data)>(
                TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            appliesTo: static toast => toast.Content is ToastPresentationPolicyNotice,
            selectData: static toast => ((ToastPresentationPolicyNotice)toast.Content).Message,
            execution: ToastStackExecution.Background,
            decide: (snapshot, cancellationToken) =>
            {
                var item = snapshot.Items.Single();
                started.TrySetResult((Dispatcher.UIThread.CheckAccess(), item.PolicyData));
                release.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout, cancellationToken).GetAwaiter()
                    .GetResult();
                return new([], [item.Id]);
            });

        // Act
        var suppressed = fixture.ShowPolicyToast(new ToastPresentationPolicyNotice("review", Muted: true));
        try
        {
            var invocation = await started.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout);
            _ = fixture.Session.Toasts.ShowAsync("ordinary");
            Dispatcher.UIThread.RunJobs();

            // Assert
            invocation.Should().Be((false, "review"));
            fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("ordinary");
            suppressed.IsCompleted.Should().BeFalse();
        }
        finally
        {
            release.TrySetResult();
        }

        (await suppressed.WaitAsync(ToastPresentationPolicyFixture.Timeout)).Should()
            .Be(new OverlayResult<bool>.Closed(OverlayDismissal.DismissedByPolicy));
    }

    [AvaloniaFact]
    public async Task BackgroundPolicy_StaleDismissalIsIgnoredWhenAnotherSelectedToastArrives()
    {
        // Arrange
        await using var fixture = new ToastPresentationPolicyFixture();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var invocations = 0;
        var bothVisible = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ((INotifyCollectionChanged)fixture.Host.Toasts).CollectionChanged += (_, _) =>
        {
            if (fixture.Host.Toasts.Count == 2)
            {
                bothVisible.TrySetResult();
            }
        };
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            appliesTo: static toast => toast.Content is ToastPresentationPolicyNotice,
            execution: ToastStackExecution.Background,
            decide: (snapshot, _) =>
            {
                if (Interlocked.Increment(ref invocations) == 1)
                {
                    started.TrySetResult();
                    release.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout).GetAwaiter().GetResult();
                    return new([], [snapshot.Items.Single().Id]);
                }

                return new(
                    snapshot.Items.OrderByDescending(item => item.ArrivalOrder).Select(item => item.Id).ToArray(), []);
            });

        // Act
        var first = fixture.ShowPolicyToast(new ToastPresentationPolicyNotice("first", Muted: false));
        try
        {
            await started.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout);
            _ = fixture.ShowPolicyToast(new ToastPresentationPolicyNotice("second", Muted: false));
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            release.TrySetResult();
        }

        await bothVisible.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout);

        // Assert
        first.IsCompleted.Should().BeFalse();
        invocations.Should().Be(2);
        fixture.Host.Toasts.Select(toast => ((ToastPresentationPolicyNotice)toast.Content).Message).Should()
            .Equal("second", "first");
    }

    [AvaloniaFact]
    public async Task ReplacingBackgroundPolicy_InlinePolicyAppliesBeforeOldWorkerFinishes()
    {
        // Arrange
        await using var fixture = new ToastPresentationPolicyFixture();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            execution: ToastStackExecution.Background,
            decide: (snapshot, _) =>
            {
                started.TrySetResult();
                release.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout).GetAwaiter().GetResult();
                return new([], [snapshot.Items.Single().Id]);
            });
        var toast = fixture.Session.Toasts.ShowAsync("selected");

        // Act
        try
        {
            await started.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout);
            fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
                decide: static (snapshot, _) => new([snapshot.Items.Single().Id], []));

            // Assert
            fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("selected");
            toast.IsCompleted.Should().BeFalse();
        }
        finally
        {
            release.TrySetResult();
        }
    }

    [AvaloniaFact]
    public async Task BackgroundPolicy_RejectsDecisionAfterOrdinaryInputHidesSelectedToast()
    {
        // Arrange
        await using var fixture = new ToastPresentationPolicyFixture();
        fixture.Host.MaxVisibleToasts = 1;
        var key = new ToastKey("selected");
        var selected = fixture.Session.Toasts.ShowAsync(key, "selected");
        Dispatcher.UIThread.RunJobs();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var capturedHiddenToast = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            appliesTo: toast => toast.Key == key,
            execution: ToastStackExecution.Background,
            decide: (snapshot, _) =>
            {
                var item = snapshot.Items.Single();
                if (item.IsVisible)
                {
                    started.TrySetResult();
                    release.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout).GetAwaiter().GetResult();
                    return new([], [item.Id]);
                }

                capturedHiddenToast.TrySetResult(true);
                return new([], []);
            });

        // Act
        try
        {
            await started.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout);
            _ = fixture.Session.Toasts.ShowAsync<string, bool>("input", static context => context.Input);
            Dispatcher.UIThread.RunJobs();
            fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("input");
        }
        finally
        {
            release.TrySetResult();
        }

        // Assert
        (await capturedHiddenToast.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout)).Should().BeTrue();
        selected.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task BackgroundPolicy_ReplacementByKeyCannotInheritStaleDismissal()
    {
        // Arrange
        await using var fixture = new ToastPresentationPolicyFixture();
        var key = new ToastKey("keyed");
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var replacementVisible = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ((INotifyCollectionChanged)fixture.Host.Toasts).CollectionChanged += (_, _) =>
        {
            if (fixture.Host.Toasts.Any(toast => Equals(toast.Content, "replacement")))
            {
                replacementVisible.TrySetResult();
            }
        };
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            appliesTo: toast => toast.Key == key,
            selectData: static toast => toast.Content,
            execution: ToastStackExecution.Background,
            decide: (snapshot, _) =>
            {
                var item = snapshot.Items.Single();
                if (Equals(item.PolicyData, "original"))
                {
                    started.TrySetResult();
                    release.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout).GetAwaiter().GetResult();
                    return new([], [item.Id]);
                }

                return new([item.Id], []);
            });

        // Act
        var original = fixture.Session.Toasts.ShowAsync(key, "original");
        Task<OverlayDismissal> replacement;
        try
        {
            await started.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout);
            replacement = fixture.Session.Toasts.ShowAsync(key, "replacement");
            (await original.WaitAsync(ToastPresentationPolicyFixture.Timeout)).Should().Be(OverlayDismissal.Replaced);
        }
        finally
        {
            release.TrySetResult();
        }

        // Assert
        await replacementVisible.Task.WaitAsync(ToastPresentationPolicyFixture.Timeout);
        replacement.IsCompleted.Should().BeFalse();
    }
}
