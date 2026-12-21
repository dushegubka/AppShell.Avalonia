namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack;

using System.Collections.Specialized;
using System.ComponentModel;
using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastObserverTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task RemovingToast_ThrowingObserver_DeliversOtherNotificationsAndFillsSlot(bool positioned,
        bool observeView)
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        var toasts = f.Session.Toasts;
        var active = positioned
            ? toasts.ShowAtAsync(new Point(18, 30), "active")
            : toasts.ShowAsync("active");
        var waiting = toasts.ShowAsync("waiting");
        Dispatcher.UIThread.RunJobs();
        var view = positioned ? f.Host.PositionedToasts : f.Host.CornerToasts;
        INotifyCollectionChanged source = observeView ? view : f.Host.Toasts;
        var removals = 0;
        source.CollectionChanged += static (_, args) =>
        {
            if (args.Action == NotifyCollectionChangedAction.Remove)
            {
                throw new FormatException();
            }
        };
        source.CollectionChanged += (_, args) =>
        {
            if (args.Action == NotifyCollectionChangedAction.Remove)
            {
                removals++;
            }
        };

        // Act
        f.Host.Toasts.Single().DismissCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await active.WaitAsync(_timeout)).Should().Be(OverlayDismissal.Dismissed);
        removals.Should().Be(1);
        f.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("waiting");
        f.Host.CornerToasts.Single().Should().BeSameAs(f.Host.Toasts.Single());
        f.Host.PositionedToasts.Should().BeEmpty();
        waiting.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task AddingToast_ThrowingCountObserver_DoesNotAbortTheShow()
    {
        // Arrange
        await using var f = new ToastTimingFixture(1);
        INotifyPropertyChanged source = f.Host.Toasts;
        source.PropertyChanged += static (_, _) => throw new FormatException();
        var delivered = 0;
        source.PropertyChanged += (_, _) => delivered++;

        // Act
        var shown = f.Session.Toasts.ShowAsync("visible");
        Dispatcher.UIThread.RunJobs();

        // Assert
        delivered.Should().BePositive();
        f.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("visible");
        f.Host.CornerToasts.Single().Should().BeSameAs(f.Host.Toasts.Single());
        f.Clock.Timers.Single().InvokeCallback();
        (await shown.WaitAsync(_timeout)).Should().Be(OverlayDismissal.TimedOut);
    }
}
