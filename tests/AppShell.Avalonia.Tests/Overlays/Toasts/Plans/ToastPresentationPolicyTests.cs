namespace AppShell.Avalonia.Tests.Overlays.Toasts.Plans;

using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Plans.Support;

public sealed class ToastPresentationPolicyTests
{
    [AvaloniaFact]
    public async Task InlinePolicy_DismissesSelectedToastAndLeavesOrdinaryToastVisible()
    {
        // Arrange
        await using var fixture = new ToastPresentationPolicyFixture();
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            appliesTo: static toast => toast.Content is ToastPresentationPolicyNotice,
            selectData: static toast => ((ToastPresentationPolicyNotice)toast.Content).Muted,
            decide: static (snapshot, _) =>
            {
                var item = snapshot.Items.Single();
                return item.PolicyData is true ? new([], [item.Id]) : new([item.Id], []);
            });

        // Act
        _ = fixture.Session.Toasts.ShowAsync("ordinary");
        var suppressed = fixture.ShowPolicyToast(new ToastPresentationPolicyNotice("muted", Muted: true));
        _ = fixture.ShowPolicyToast(new ToastPresentationPolicyNotice("important", Muted: false));
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await suppressed.WaitAsync(ToastPresentationPolicyFixture.Timeout)).Should()
            .Be(new OverlayResult<bool>.Closed(OverlayDismissal.DismissedByPolicy));
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("ordinary", new ToastPresentationPolicyNotice("important", Muted: false));
    }

    [AvaloniaFact]
    public async Task Plan_RespectsHostCapacityAndReusesAlreadyVisiblePresentation()
    {
        // Arrange
        await using var fixture = new ToastPresentationPolicyFixture();
        fixture.Host.MaxVisibleToasts = 2;
        fixture.Host.MaxVisibleInteractiveToasts = 1;
        var reversed = false;
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            appliesTo: static toast => toast.Content is ToastPresentationPolicyNotice,
            decide: (snapshot, _) => new(
                (reversed ? snapshot.Items.Reverse() : snapshot.Items).Select(item => item.Id).ToArray(), []));
        _ = fixture.Session.Toasts.ShowAsync("ordinary");
        _ = fixture.ShowPolicyToast(new ToastPresentationPolicyNotice("first", Muted: false));
        _ = fixture.ShowPolicyToast(new ToastPresentationPolicyNotice("second", Muted: false));
        Dispatcher.UIThread.RunJobs();
        var first = fixture.Host.Toasts.Last();

        // Act
        reversed = true;
        fixture.Host.RefreshToastStackPolicy();

        // Assert
        fixture.Host.Toasts.Select(toast => toast.Content).Should()
            .Equal("ordinary", new ToastPresentationPolicyNotice("second", Muted: false));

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
        await using var fixture = new ToastPresentationPolicyFixture();
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            appliesTo: static toast => toast.Content is ToastPresentationPolicyNotice,
            execution: ToastStackExecution.Background,
            decide: static (snapshot, _) =>
            {
                var id = snapshot.Items.Single().Id;
                return new([id], [id]);
            });

        // Act
        _ = fixture.Session.Toasts.ShowAsync("ordinary");
        var selected = fixture.ShowPolicyToast(new ToastPresentationPolicyNotice("selected", Muted: false));

        // Assert
        (await selected.WaitAsync(ToastPresentationPolicyFixture.Timeout)).Should()
            .Be(new OverlayResult<bool>.Closed(OverlayDismissal.PolicyFailed));
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("ordinary");
    }
}
