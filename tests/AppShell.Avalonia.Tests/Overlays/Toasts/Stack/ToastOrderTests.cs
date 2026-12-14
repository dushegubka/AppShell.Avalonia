namespace AppShell.Avalonia.Tests.Overlays.Toasts.Stack;

using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class ToastOrderTests
{
    [AvaloniaFact]
    public async Task PolicyOrder_DeterminesAdmissionAndTrimming()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(0);
        fixture.Host.ToastStackPolicy =
            ToastStackPolicies.OrderBy(static toasts => toasts.OrderByDescending(toast => toast.ArrivalOrder));
        _ = fixture.Session.Toasts.ShowAsync("first");
        _ = fixture.Session.Toasts.ShowAsync("second");
        _ = fixture.Session.Toasts.ShowAsync("third");
        Dispatcher.UIThread.RunJobs();

        // Act
        fixture.Host.MaxVisibleToasts = 2;

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should().Equal("third", "second");

        // Act
        fixture.Host.MaxVisibleToasts = 1;

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("third");
    }

    [AvaloniaFact]
    public async Task PolicyOrder_PreemptsFromTheEndOfItsOrder()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(2);
        fixture.Host.ToastStackPolicy = ToastStackPolicies.OrderBy(NewestInputFirst,
            static (incoming, visible) => incoming.IsInteractive && !visible.IsInteractive);
        var first = fixture.Session.Toasts.ShowAsync("older");
        _ = fixture.Session.Toasts.ShowAsync("newer");
        Dispatcher.UIThread.RunJobs();

        // Act
        _ = fixture.Session.Toasts.ShowAsync<string, bool>("input", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should().Equal("newer", "input");
        first.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task PolicyOrder_SkipsAnInteractiveToastWhenItsQuotaIsFull()
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(0);
        fixture.Host.MaxVisibleInteractiveToasts = 1;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.OrderBy(NewestInputFirst);
        _ = fixture.Session.Toasts.ShowAsync<string, bool>("older input", static context => context.Input);
        _ = fixture.Session.Toasts.ShowAsync("notification");
        _ = fixture.Session.Toasts.ShowAsync<string, bool>("newer input", static context => context.Input);
        Dispatcher.UIThread.RunJobs();

        // Act
        fixture.Host.MaxVisibleToasts = 2;

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should().Equal("newer input", "notification");
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PolicyOrder_RejectsDuplicatesOrOmissionsBeforeChangingVisibleToasts(bool duplicate)
    {
        // Arrange
        await using var fixture = new ToastTimingFixture(1);
        var originalPolicy = fixture.Host.ToastStackPolicy;
        var visible = fixture.Session.Toasts.ShowAsync("visible");
        _ = fixture.Session.Toasts.ShowAsync("waiting");
        Dispatcher.UIThread.RunJobs();

        // Act
        Action setPolicy = () =>
            fixture.Host.ToastStackPolicy =
                ToastStackPolicies.OrderBy(toasts => duplicate ? toasts.Append(toasts[0]) : toasts.Skip(1));

        // Assert
        setPolicy.Should().Throw<InvalidOperationException>().WithMessage("*exactly once*");
        fixture.Host.ToastStackPolicy.Should().BeSameAs(originalPolicy);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("visible");

        // Act
        fixture.Host.Toasts[0].DismissCommand.Execute(null);

        // Assert
        (await visible.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(OverlayDismissal.Dismissed);
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("waiting");
    }

    private static IEnumerable<ToastStackItem> NewestInputFirst(IReadOnlyList<ToastStackItem> toasts) =>
        toasts.OrderByDescending(toast => toast.IsInteractive).ThenByDescending(toast => toast.ArrivalOrder);
}
