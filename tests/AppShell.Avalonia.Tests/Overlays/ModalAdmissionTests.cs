namespace AppShell.Avalonia.Tests.Overlays;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ModalAdmissionTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReentrantCloseNotification_CreatesOnlyTheOldestWaitingForm(bool alreadyWaiting)
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var dialogs = f.Session.Dialogs;
        var created = new List<int>();

        object Form(OverlayContext<int, int> context)
        {
            created.Add(context.Input);
            return context.Input;
        }

        var first = dialogs.ShowAsync<int, int>(1, Form);
        if (alreadyWaiting)
        {
            _ = dialogs.ShowAsync<int, int>(2, Form);
        }

        Dispatcher.UIThread.RunJobs();
        var notified = false;
        f.Host.PropertyChanged += (sender, change) =>
        {
            if (change.Property == AppShellOverlayHost.HasModalProperty && change.NewValue is false && !notified)
            {
                notified = true;
                _ = dialogs.ShowAsync<int, int>(3, Form);
                _ = dialogs.ShowAsync<int, int>(4, Form);
                Dispatcher.UIThread.RunJobs();
            }
        };

        // Act
        f.Host.Dialog!.DismissCommand.Execute(null);
        await first.WaitAsync(_timeout);
        Dispatcher.UIThread.RunJobs();

        // Assert
        notified.Should().BeTrue();
        created.Should().Equal(1, alreadyWaiting ? 2 : 3);
        f.Host.Dialog!.Content.Should().Be(created[1]);
    }

    [AvaloniaFact]
    public async Task InvalidAndCancelledRequests_CompleteThroughTheTaskWithoutInvokingFactory()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var calls = 0;

        object Form(OverlayContext<int, int> context)
        {
            calls++;
            return context.Input;
        }

        // Act
        var invalid = f.Session.Toasts.ShowAsync<int, int>(1, Form, TimeSpan.Zero);
        var cancelled = f.Session.Dialogs.ShowAsync<int, int>(2, Form, new CancellationToken(true));

        // Assert
        Func<Task> wait = () => invalid.WaitAsync(_timeout);
        await wait.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("duration");
        (await cancelled.WaitAsync(_timeout)).Should().Be(new OverlayResult<int>.Closed(OverlayDismissal.Cancelled));
        calls.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task Queue_HostCloses_WaitersCompleteWithoutCreatingViews()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var calls = 0;
        var requests = Enumerable.Range(0, 5).Select(i =>
            f.Session.Dialogs.ShowAsync<int, bool>(i, context =>
            {
                calls++;
                return context.Input;
            })).ToArray();
        Dispatcher.UIThread.RunJobs();

        // Act
        f.Window.Close();
        var results = await Task.WhenAll(requests).WaitAsync(_timeout);

        // Assert
        results.Should()
            .OnlyContain(result => result.Equals(new OverlayResult<bool>.Closed(OverlayDismissal.HostClosed)));
        calls.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(2)]
    public async Task Modals_ReserveBeforeCreatingContent_AndCancelPending(int capacity)
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        f.Host.MaxPendingModals = capacity;
        using var stop = new CancellationTokenSource();
        var factories = 0;

        object Form(OverlayContext<int, int> context)
        {
            factories++;
            return context.Input;
        }

        // Act
        var first = f.Session.Dialogs.ShowAsync<int, int>(1, Form);
        var pending = Enumerable.Range(0, capacity)
            .Select(i => f.Session.Dialogs.ShowAsync<int, int>(i, Form, stop.Token)).ToArray();
        var overflow = f.Session.BottomSheets.ShowAsync<int, int>(5, Form);
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await overflow.WaitAsync(_timeout)).Should().Be(new OverlayResult<int>.Closed(OverlayDismissal.QueueFull));
        factories.Should().Be(1);
        stop.Cancel();
        foreach (var request in pending)
        {
            (await request.WaitAsync(_timeout)).Should().Be(new OverlayResult<int>.Closed(OverlayDismissal.Cancelled));
        }

        first.IsCompleted.Should().BeFalse();
        factories.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task FullToastQueue_RejectsBeforeInteractiveFactory()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        f.Host.MaxPendingToasts = 0;
        var active = f.Session.Toasts.ShowAsync("visible");
        var created = false;
        Dispatcher.UIThread.RunJobs();

        // Act
        var result = await f.Session.Toasts.ShowAsync<int, bool>(42, _ =>
        {
            created = true;
            return "edit";
        }).WaitAsync(_timeout);

        // Assert
        result.Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.QueueFull));
        created.Should().BeFalse();
        active.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task FailedDeferredFactory_AllowsNextRequestToOpen()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        OverlayContext<int, int>? current = null;
        var active = f.Session.Dialogs.ShowAsync<int, int>(1, c => current = c);
        var bad = f.Session.Dialogs.ShowAsync<int, int>(2, _ => throw new FormatException());
        var last = f.Session.Dialogs.ShowAsync<int, int>(3, c => c.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        bad.IsCompleted.Should().BeFalse();
        current!.Complete(1);
        await active.WaitAsync(_timeout);
        Func<Task> wait = () => bad.WaitAsync(_timeout);

        // Assert
        await wait.Should().ThrowAsync<FormatException>();
        Dispatcher.UIThread.RunJobs();
        f.Host.Dialog!.Content.Should().Be(3);
        last.IsCompleted.Should().BeFalse();
    }
}
