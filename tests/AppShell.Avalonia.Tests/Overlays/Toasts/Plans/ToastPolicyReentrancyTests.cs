namespace AppShell.Avalonia.Tests.Overlays.Toasts.Plans;

using System.Collections.Specialized;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Plans.Support;

public sealed class ToastPolicyReentrancyTests
{
    [AvaloniaFact]
    public async Task PredicateThatSwitchesPolicy_DoesNotLeaveTheNewToastInOldScope()
    {
        // Arrange
        await using var fixture = new ToastPresentationPolicyFixture();
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            appliesTo: _ =>
            {
                fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
                return true;
            },
            decide: static (snapshot, _) => new([], [snapshot.Items.Single().Id]));

        // Act
        _ = fixture.Session.Toasts.ShowAsync("ordinary");
        Dispatcher.UIThread.RunJobs();

        // Assert
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("ordinary");
    }

    [AvaloniaFact]
    public async Task PredicateThatCancelsRequest_CannotPublishTheCancelledToast()
    {
        // Arrange
        await using var fixture = new ToastPresentationPolicyFixture();
        using var cancellation = new CancellationTokenSource();
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            appliesTo: _ =>
            {
                cancellation.Cancel();
                return true;
            },
            decide: static (snapshot, _) => new([snapshot.Items.Single().Id], []));

        // Act
        var toast = await fixture.Session.Toasts.ShowAsync("cancelled", cancellationToken: cancellation.Token)
            .WaitAsync(ToastPresentationPolicyFixture.Timeout);

        // Assert
        toast.Should().Be(OverlayDismissal.Cancelled);
        fixture.Host.Toasts.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task ScopedReplacement_WhenRemovalClosesHost_CompletesAsHostClosed()
    {
        // Arrange
        await using var fixture = new ToastPresentationPolicyFixture();
        var key = new ToastKey("keyed");
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            appliesTo: toast => toast.Key == key,
            decide: static (snapshot, _) => new([snapshot.Items.Single().Id], []));
        var original = fixture.Session.Toasts.ShowAsync(key, "original");
        Dispatcher.UIThread.RunJobs();
        ((INotifyCollectionChanged)fixture.Host.Toasts).CollectionChanged += (_, args) =>
        {
            if (args.Action == NotifyCollectionChangedAction.Remove)
            {
                fixture.CloseWindow();
            }
        };

        // Act
        var replacement = fixture.Session.Toasts.ShowAsync(key, "replacement");

        // Assert
        (await original.WaitAsync(ToastPresentationPolicyFixture.Timeout)).Should().Be(OverlayDismissal.Replaced);
        (await replacement.WaitAsync(ToastPresentationPolicyFixture.Timeout)).Should().Be(OverlayDismissal.HostClosed);
        fixture.Host.Toasts.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task ScopedReplacement_WhenRemovalSwitchesPolicy_UsesTheNewPolicy()
    {
        // Arrange
        await using var fixture = new ToastPresentationPolicyFixture();
        var key = new ToastKey("keyed");
        fixture.Host.ToastStackPolicy = ToastStackPolicies.Custom(
            appliesTo: toast => toast.Key == key,
            selectData: static toast => toast.Content,
            decide: static (snapshot, _) =>
            {
                var item = snapshot.Items.Single();
                return Equals(item.PolicyData, "original") ? new([item.Id], []) : new([], [item.Id]);
            });
        var original = fixture.Session.Toasts.ShowAsync(key, "original");
        Dispatcher.UIThread.RunJobs();
        ((INotifyCollectionChanged)fixture.Host.Toasts).CollectionChanged += (_, args) =>
        {
            if (args.Action == NotifyCollectionChangedAction.Remove)
            {
                fixture.Host.ToastStackPolicy = ToastStackPolicies.Fifo;
            }
        };

        // Act
        var replacement = fixture.Session.Toasts.ShowAsync(key, "replacement");
        Dispatcher.UIThread.RunJobs();

        // Assert
        (await original.WaitAsync(ToastPresentationPolicyFixture.Timeout)).Should().Be(OverlayDismissal.Replaced);
        replacement.IsCompleted.Should().BeFalse();
        fixture.Host.Toasts.Should().ContainSingle().Which.Content.Should().Be("replacement");
    }
}
