namespace AppShell.Avalonia.Tests.Overlays;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class OverlayCapabilityTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task Toast_DoesNotAdvertiseModalCapabilitiesOrAcceptAnIgnoredGuard()
    {
        // Arrange
        await using var fixture = new BottomSheetFixture();
        var ready = new TaskCompletionSource<OverlayContext<int, int>>(TaskCreationOptions
            .RunContinuationsAsynchronously);
        var shown = fixture.Session.Toasts.ShowAsync<int, int>(1, context =>
        {
            ready.SetResult(context);
            return "edit";
        });

        // Act
        var toast = await ready.Task.WaitAsync(_timeout);
        Action assign = () => ((IDismissalGuard)toast).CanDismissAsync = _ => ValueTask.FromResult(false);

        // Assert
        toast.Dismissal.Should().BeNull();
        toast.BottomSheet.Should().BeNull();
        assign.Should().Throw<InvalidOperationException>();
        toast.Cancel();
        (await shown.WaitAsync(_timeout)).Should().Be(new OverlayResult<int>.Closed(OverlayDismissal.Cancelled));
    }

    [AvaloniaFact]
    public async Task Dialog_GuardIsConfiguredAtCreationAndVetoesUserDismissal()
    {
        // Arrange
        await using var f = new BottomSheetFixture();
        var ready = new TaskCompletionSource<OverlayContext<int, int>>(TaskCreationOptions
            .RunContinuationsAsynchronously);
        var checkedGuard = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var shown = f.Session.Dialogs.ShowAsync<int, int>(1, context =>
        {
            context.Dismissal!.CanDismissAsync = _ =>
            {
                checkedGuard.TrySetResult();
                return ValueTask.FromResult(false);
            };
            ready.SetResult(context);
            return "form";
        });
        var form = await ready.Task.WaitAsync(_timeout);

        // Act
        Action late = () => form.Dismissal!.CanDismissAsync = _ => ValueTask.FromResult(true);
        form.Cancel();
        await checkedGuard.Task.WaitAsync(_timeout);

        // Assert
        late.Should().Throw<InvalidOperationException>();
        shown.IsCompleted.Should().BeFalse();
        form.Complete(7);
        (await shown.WaitAsync(_timeout)).Should().Be(new OverlayResult<int>.Completed(7));
        form.Dismissal.Should().BeNull();
    }

    [AvaloniaFact]
    public async Task Confirmation_DifferentiatesExplicitRefusalAndMissingHost()
    {
        // Arrange
        await using var session = new AppShellSession();
        await using var f = new BottomSheetFixture();

        // Act
        var missing = await session.Dialogs.ConfirmDetailedAsync("question").WaitAsync(_timeout);
        var shown = f.Session.Dialogs.ConfirmDetailedAsync("question");
        await f.LayoutAsync();
        var prompt = f.Host.Dialog!.Content.Should().BeOfType<ConfirmationPrompt>().Which;
        prompt.CancelCommand.Execute(null);

        // Assert
        missing.Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.HostClosed));
        (await shown.WaitAsync(_timeout)).Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.Cancelled));
        (await session.Dialogs.ConfirmAsync("question").WaitAsync(_timeout)).Should().BeFalse();
    }
}
