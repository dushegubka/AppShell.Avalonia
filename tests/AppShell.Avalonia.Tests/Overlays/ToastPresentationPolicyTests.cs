namespace AppShell.Avalonia.Tests.Overlays;

using System.Collections.Specialized;
using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;

public sealed class ToastPresentationPolicyTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task InlinePolicy_DismissesSelectedToastAndLeavesOrdinaryToastVisible()
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            appliesTo: static toast => toast.Content is PolicyNotice,
            selectData: static toast => ((PolicyNotice)toast.Content).Muted,
            decide: static (snapshot, _) =>
            {
                var item = snapshot.Items.Single();
                return item.PolicyData is true ? new([], [item.Id]) : new([item.Id], []);
            });

        // Act
        _ = fixture.Session.Toasts.Show("ordinary");
        var suppressed = fixture.ShowPolicyToast(new PolicyNotice("muted", Muted: true));
        _ = fixture.ShowPolicyToast(new PolicyNotice("important", Muted: false));
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await suppressed.WaitAsync(_timeout)).Should()
            .Be(new OverlayResult<bool>.Closed(OverlayDismissal.DismissedByPolicy));
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("ordinary", new PolicyNotice("important", Muted: false));
    }

    [AvaloniaFact]
    public async Task BackgroundPolicy_OrdinaryToastAppearsWhilePolicyIsStillRunning()
    {
        // Arrange
        await using var fixture = new Fixture();
        var started = new TaskCompletionSource<(bool IsUiThread, object? Data)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            appliesTo: static toast => toast.Content is PolicyNotice,
            selectData: static toast => ((PolicyNotice)toast.Content).Message,
            execution: ToastStackExecution.Background,
            decide: (snapshot, cancellationToken) =>
            {
                var item = snapshot.Items.Single();
                started.TrySetResult((Dispatcher.UIThread.CheckAccess(), item.PolicyData));
                release.Task.WaitAsync(_timeout, cancellationToken).GetAwaiter().GetResult();
                return new([], [item.Id]);
            });

        // Act
        var suppressed = fixture.ShowPolicyToast(new PolicyNotice("review", Muted: true));
        try
        {
            var invocation = await started.Task.WaitAsync(_timeout);
            _ = fixture.Session.Toasts.Show("ordinary");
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

        (await suppressed.WaitAsync(_timeout)).Should()
            .Be(new OverlayResult<bool>.Closed(OverlayDismissal.DismissedByPolicy));
    }

    [AvaloniaFact]
    public async Task BackgroundPolicy_StaleDismissalIsIgnoredWhenAnotherSelectedToastArrives()
    {
        // Arrange
        await using var fixture = new Fixture();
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
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            appliesTo: static toast => toast.Content is PolicyNotice,
            execution: ToastStackExecution.Background,
            decide: (snapshot, _) =>
            {
                if (Interlocked.Increment(ref invocations) == 1)
                {
                    started.TrySetResult();
                    release.Task.WaitAsync(_timeout).GetAwaiter().GetResult();
                    return new([], [snapshot.Items.Single().Id]);
                }

                return new(snapshot.Items.OrderByDescending(item => item.ArrivalOrder).Select(item => item.Id).ToArray(), []);
            });

        // Act
        var first = fixture.ShowPolicyToast(new PolicyNotice("first", Muted: false));
        try
        {
            await started.Task.WaitAsync(_timeout);
            _ = fixture.ShowPolicyToast(new PolicyNotice("second", Muted: false));
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            release.TrySetResult();
        }

        await bothVisible.Task.WaitAsync(_timeout);

        // Assert
        first.IsCompleted.Should().BeFalse();
        invocations.Should().Be(2);
        fixture.Host.Toasts.Select(toast => ((PolicyNotice)toast.Content).Message).Should().Equal("second", "first");
    }

    [AvaloniaFact]
    public async Task ReplacingBackgroundPolicy_InlinePolicyAppliesBeforeOldWorkerFinishes()
    {
        // Arrange
        await using var fixture = new Fixture();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            execution: ToastStackExecution.Background,
            decide: (snapshot, _) =>
            {
                started.TrySetResult();
                release.Task.WaitAsync(_timeout).GetAwaiter().GetResult();
                return new([], [snapshot.Items.Single().Id]);
            });
        var toast = fixture.Session.Toasts.Show("selected");

        // Act
        try
        {
            await started.Task.WaitAsync(_timeout);
            fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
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
    public async Task PredicateThatSwitchesPolicy_DoesNotLeaveTheNewToastInOldScope()
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            appliesTo: _ =>
            {
                fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
                return true;
            },
            decide: static (snapshot, _) => new([], [snapshot.Items.Single().Id]));

        // Act
        _ = fixture.Session.Toasts.Show("ordinary");
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("ordinary");
    }

    [AvaloniaFact]
    public async Task PredicateThatCancelsRequest_CannotPublishTheCancelledToast()
    {
        // Arrange
        await using var fixture = new Fixture();
        using var cancellation = new CancellationTokenSource();
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            appliesTo: _ =>
            {
                cancellation.Cancel();
                return true;
            },
            decide: static (snapshot, _) => new([snapshot.Items.Single().Id], []));

        // Act
        var toast = await fixture.Session.Toasts.Show("cancelled", cancellationToken: cancellation.Token)
            .WaitAsync(_timeout);

        // Assert
        toast.Should().Be(OverlayDismissal.Cancelled);
        fixture.Host.Toasts.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task BackgroundPolicy_RejectsDecisionAfterOrdinaryInputHidesSelectedToast()
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Host.MaxVisibleToasts = 1;
        var key = new ToastKey("selected");
        var selected = fixture.Session.Toasts.Show(key, "selected");
        Dispatcher.UIThread.RunJobs();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var capturedHiddenToast = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            appliesTo: toast => toast.Key == key,
            execution: ToastStackExecution.Background,
            decide: (snapshot, _) =>
            {
                var item = snapshot.Items.Single();
                if (item.IsVisible)
                {
                    started.TrySetResult();
                    release.Task.WaitAsync(_timeout).GetAwaiter().GetResult();
                    return new([], [item.Id]);
                }

                capturedHiddenToast.TrySetResult(true);
                return new([], []);
            });

        // Act
        try
        {
            await started.Task.WaitAsync(_timeout);
            _ = fixture.Session.Toasts.ShowAsync<string, bool>("input", static context => context.Input);
            Dispatcher.UIThread.RunJobs();
            fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("input");
        }
        finally
        {
            release.TrySetResult();
        }

        // Assert
        (await capturedHiddenToast.Task.WaitAsync(_timeout)).Should().BeTrue();
        selected.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task BackgroundPolicy_ReplacementByKeyCannotInheritStaleDismissal()
    {
        // Arrange
        await using var fixture = new Fixture();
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
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            appliesTo: toast => toast.Key == key,
            selectData: static toast => toast.Content,
            execution: ToastStackExecution.Background,
            decide: (snapshot, _) =>
            {
                var item = snapshot.Items.Single();
                if (Equals(item.PolicyData, "original"))
                {
                    started.TrySetResult();
                    release.Task.WaitAsync(_timeout).GetAwaiter().GetResult();
                    return new([], [item.Id]);
                }

                return new([item.Id], []);
            });

        // Act
        var original = fixture.Session.Toasts.Show(key, "original");
        Task<OverlayDismissal> replacement;
        try
        {
            await started.Task.WaitAsync(_timeout);
            replacement = fixture.Session.Toasts.Show(key, "replacement");
            (await original.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Replaced);
        }
        finally
        {
            release.TrySetResult();
        }

        // Assert
        await replacementVisible.Task.WaitAsync(_timeout);
        replacement.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ScopedReplacement_WhenRemovalClosesHost_CompletesAsHostClosed()
    {
        // Arrange
        await using var fixture = new Fixture();
        var key = new ToastKey("keyed");
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            appliesTo: toast => toast.Key == key,
            decide: static (snapshot, _) => new([snapshot.Items.Single().Id], []));
        var original = fixture.Session.Toasts.Show(key, "original");
        Dispatcher.UIThread.RunJobs();
        ((INotifyCollectionChanged)fixture.Host.Toasts).CollectionChanged += (_, args) =>
        {
            if (args.Action == NotifyCollectionChangedAction.Remove)
            {
                fixture.CloseWindow();
            }
        };

        // Act
        var replacement = fixture.Session.Toasts.Show(key, "replacement");

        // Assert
        (await original.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Replaced);
        (await replacement.WaitAsync(_timeout)).Should().Be(OverlayDismissal.HostClosed);
        fixture.Host.Toasts.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task ScopedReplacement_WhenRemovalSwitchesPolicy_UsesTheNewPolicy()
    {
        // Arrange
        await using var fixture = new Fixture();
        var key = new ToastKey("keyed");
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            appliesTo: toast => toast.Key == key,
            selectData: static toast => toast.Content,
            decide: static (snapshot, _) =>
            {
                var item = snapshot.Items.Single();
                return Equals(item.PolicyData, "original") ? new([item.Id], []) : new([], [item.Id]);
            });
        var original = fixture.Session.Toasts.Show(key, "original");
        Dispatcher.UIThread.RunJobs();
        ((INotifyCollectionChanged)fixture.Host.Toasts).CollectionChanged += (_, args) =>
        {
            if (args.Action == NotifyCollectionChangedAction.Remove)
            {
                fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
            }
        };

        // Act
        var replacement = fixture.Session.Toasts.Show(key, "replacement");
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await original.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Replaced);
        replacement.IsCompleted.Should().BeFalse();
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("replacement");
    }

    [AvaloniaFact]
    public async Task Plan_RespectsHostCapacityAndReusesAlreadyVisiblePresentation()
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Host.MaxVisibleToasts = 2;
        fixture.Host.MaxVisibleInteractiveToasts = 1;
        var reversed = false;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            appliesTo: static toast => toast.Content is PolicyNotice,
            decide: (snapshot, _) => new(
                (reversed ? snapshot.Items.Reverse() : snapshot.Items).Select(item => item.Id).ToArray(), []));
        _ = fixture.Session.Toasts.Show("ordinary");
        _ = fixture.ShowPolicyToast(new PolicyNotice("first", Muted: false));
        _ = fixture.ShowPolicyToast(new PolicyNotice("second", Muted: false));
        Dispatcher.UIThread.RunJobs();
        var first = fixture.Host.Toasts.Last();

        // Act
        reversed = true;
        fixture.Host.RefreshToastStackPolicy();

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("ordinary", new PolicyNotice("second", Muted: false));

        // Act
        reversed = false;
        fixture.Host.RefreshToastStackPolicy();

        // Assert
        fixture.Host.Toasts.Last().Should().BeSameAs(first);
    }

    [AvaloniaFact]
    public async Task BackgroundPolicy_InvalidPlanCompletesSelectedToastWithPolicyFailure()
    {
        // Arrange
        await using var fixture = new Fixture();
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Create(
            appliesTo: static toast => toast.Content is PolicyNotice,
            execution: ToastStackExecution.Background,
            decide: static (snapshot, _) =>
            {
                var id = snapshot.Items.Single().Id;
                return new([id], [id]);
            });

        // Act
        _ = fixture.Session.Toasts.Show("ordinary");
        var selected = fixture.ShowPolicyToast(new PolicyNotice("selected", Muted: false));

        // Assert
        (await selected.WaitAsync(_timeout)).Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.PolicyFailed));
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("ordinary");
    }

    private sealed record PolicyNotice(string Message, bool Muted);

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly Window _window;

        public Fixture()
        {
            Session = new AppShellSession();
            Host = new AppShellOverlayHost { Session = Session };
            _window = new Window { Width = 480, Height = 400, Content = Host };
            _window.Styles.Add(new FluentTheme());
            _window.Show();
        }

        public AppShellOverlayHost Host { get; }
        public AppShellSession Session { get; }

        public Task<OverlayResult<bool>> ShowPolicyToast(PolicyNotice notice) =>
            Session.Toasts.ShowAsync<PolicyNotice, bool>(notice, static context => context.Input);

        public void CloseWindow() => _window.Close();

        public async ValueTask DisposeAsync()
        {
            if (_window.IsVisible)
            {
                _window.Close();
            }

            await Session.DisposeAsync();
        }
    }
}
