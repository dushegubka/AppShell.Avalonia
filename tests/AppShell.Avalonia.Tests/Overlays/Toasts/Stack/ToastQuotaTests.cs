namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack;

using global::Avalonia;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastQuotaTests
{
    [AvaloniaFact]
    public async Task InteractiveQuota_LeavesRoomForOrdinaryToastsAndPreservesInteractiveOrder()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(3);
        fixture.Host.MaxVisibleInteractiveToasts = 1;

        // Act
        var firstInput = fixture.Session.Toasts.ShowAsync<string, bool>("first input", static context => context.Input);
        var secondInput = fixture.Session.Toasts.ShowAtAsync<string, bool>(new Point(24, 64),
            "second input", static context => context.Input);
        _ = fixture.Session.Toasts.ShowAsync("first notification");
        _ = fixture.Session.Toasts.ShowAsync("second notification");
        _ = fixture.Session.Toasts.ShowAsync("third notification");
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("first input", "first notification", "second notification");
        fixture.Host.PositionedToasts.Should().BeEmpty();
        secondInput.IsCompleted.Should().BeFalse();

        // Act
        await fixture.Session.Navigation.GoBackAsync();

        // Assert
        (await firstInput.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<bool>.Closed(OverlayDismissal.Dismissed));
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("first notification", "second notification", "second input");
        fixture.Host.PositionedToasts.Should().ContainSingle();
        secondInput.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ChangingInteractiveQuota_RequeuesOnlyInteractiveToastsAndPreservesTheirOrder()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(3);
        var first = fixture.Session.Toasts.ShowAsync<string, bool>("first input", static context => context.Input);
        var second = fixture.Session.Toasts.ShowAsync<string, bool>("second input", static context => context.Input);
        _ = fixture.Session.Toasts.ShowAsync("visible notification");
        _ = fixture.Session.Toasts.ShowAsync("waiting notification");
        Dispatcher.UIThread.RunJobs();

        // Act
        fixture.Host.MaxVisibleInteractiveToasts = 0;

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("visible notification", "waiting notification");
        first.IsCompleted.Should().BeFalse();
        second.IsCompleted.Should().BeFalse();
        fixture.Session.Navigation.CanGoBack.Should().BeFalse();

        // Act
        fixture.Host.MaxVisibleInteractiveToasts = 1;

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("visible notification", "waiting notification", "first input");

        // Act
        fixture.Host.MaxVisibleInteractiveToasts = null;

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("visible notification", "first input", "second input");

        // Act
        fixture.Host.Toasts[0].DismissCommand.Execute(null);

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("first input", "second input", "waiting notification");
    }
}
