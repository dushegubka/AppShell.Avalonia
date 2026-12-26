namespace AppShell.Avalonia.Tests.Overlays.Nesting;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Dismissal.Support;

public sealed class FactoryModalTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task CancelGuardedParent_ChildOpenedDuringCheck_IgnoresStaleApproval()
    {
        await using var f = new ModalDismissalFixture();
        var approval = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        OverlayContext<int, bool>? owner = null;
        var parent = f.Session.Dialogs.ShowAsync<int, bool>(1, context =>
        {
            owner = context;
            context.Dismissal!.CanDismissAsync = _ => new ValueTask<bool>(approval.Task);
            return f.Editor;
        });
        await f.LayoutAsync();
        owner!.Cancel();
        await f.LayoutAsync();
        var child = owner.ShowChildAsync<int, bool>(2, _ => new Button());
        await f.LayoutAsync();

        approval.SetResult(true);
        await f.LayoutAsync();

        parent.IsCompleted.Should().BeFalse();
        child.IsCompleted.Should().BeFalse();
        f.Host.Dialog!.Content.Should().BeOfType<Button>();
    }

    [AvaloniaTheory]
    [InlineData(ParentModalVisibility.Hide)]
    [InlineData(ParentModalVisibility.KeepVisible)]
    public async Task CancelGuardedParent_WhileChildIsActive_PreservesBothForms(ParentModalVisibility visibility)
    {
        await using var f = new ModalDismissalFixture();
        f.Allow = false;
        var parent = f.Show(ModalPresentation.Dialog);
        await f.LayoutAsync();
        var owner = f.Context!;
        var button = new Button();
        var child = owner.ShowChildAsync<int, bool>(2, _ => button, ModalPresentation.Dialog, visibility);
        await f.LayoutAsync();
        f.Host.Dialog!.Content.Should().BeSameAs(button);

        owner.Cancel();
        await f.LayoutAsync();

        parent.IsCompleted.Should().BeFalse();
        child.IsCompleted.Should().BeFalse();
        f.Host.Dialog!.Content.Should().BeSameAs(button);
        f.Context!.Complete("done");
        (await child.WaitAsync(_timeout)).Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.OwnerClosed));
        (await parent.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Completed("done"));
    }

    [AvaloniaTheory]
    [InlineData(ParentModalVisibility.Hide)]
    [InlineData(ParentModalVisibility.KeepVisible)]
    public async Task Child_NoServices_RestoresOriginalParentBeforeQueuedDialog(ParentModalVisibility visibility)
    {
        // Arrange
        await using var f = new ModalDismissalFixture();
        var parent = f.Show(ModalPresentation.Dialog);
        await f.LayoutAsync();
        var queued = f.Session.Dialogs.ShowAsync<int, bool>(2, _ => new Button());
        var opened =
            new TaskCompletionSource<OverlayContext<int, string>>(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        var child = f.Context!.ShowChildAsync<int, string>(42, context =>
        {
            opened.SetResult(context);
            return new TextBox();
        }, ModalPresentation.Dialog, visibility);
        var editor = await opened.Task.WaitAsync(_timeout);
        await f.LayoutAsync();

        // Assert
        editor.Input.Should().Be(42);
        (f.Host.ParentDialog is not null).Should().Be(visibility == ParentModalVisibility.KeepVisible);
        editor.Complete("accepted");
        (await child.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Completed("accepted"));
        await f.LayoutAsync();
        f.Host.Dialog!.Content.Should().BeSameAs(f.Editor);
        f.Editor.Text.Should().Be("draft");
        parent.IsCompleted.Should().BeFalse();
        queued.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Child_AdaptiveSwitchAndBack_LeavesParentActive()
    {
        // Arrange
        await using var f = new ModalDismissalFixture();
        var parent = f.Show(ModalPresentation.Dialog);
        await f.LayoutAsync();
        var view = new TextBox();
        var presentation = new ModalPresentation.Adaptive(600, ModalPlacement.BottomSheet, ModalPlacement.Dialog);
        var child = f.Context!.ShowChildAsync<int, bool>(3, _ => view, presentation,
            TestContext.Current.CancellationToken);
        await f.LayoutAsync();
        f.Host.Dialog!.Content.Should().BeSameAs(view);

        // Act
        f.Window.Width = 480;
        await f.LayoutAsync();
        f.Host.BottomSheet!.Content.Should().BeSameAs(view);
        var back = await f.Session.Navigation.GoBackAsync().WaitAsync(_timeout);

        // Assert
        back.Should().Be(NavigationResult.Completed);
        (await child.WaitAsync(_timeout)).Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.Dismissed));
        f.Host.Dialog!.Content.Should().BeSameAs(f.Editor);
        parent.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task RepeatedChildFailuresAndBack_KeepDraftAndReleaseQueueOnParentClose()
    {
        // Arrange
        await using var f = new ModalDismissalFixture();
        var parent = f.Show(ModalPresentation.Dialog);
        await f.LayoutAsync();
        var owner = f.Context!;
        var queued = f.Session.Dialogs.ShowAsync<int, bool>(2, _ => new Button());
        var error = new InvalidOperationException();

        // Act
        for (var i = 0; i < 20; i++)
        {
            var failure = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                owner.ShowChildAsync<int, bool>(i, _ => throw error).WaitAsync(_timeout));
            failure.Should().BeSameAs(error);
            var child = owner.ShowChildAsync<int, bool>(i, _ => new Button());
            await f.LayoutAsync();
            (await f.Session.Navigation.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
            (await child.WaitAsync(_timeout)).Should().BeOfType<OverlayResult<bool>.Closed>();
            await f.LayoutAsync();

            // Assert
            f.Host.Dialog!.Content.Should().BeSameAs(f.Editor);
            f.Editor.Text.Should().Be("draft");
            queued.IsCompleted.Should().BeFalse();
        }

        owner.Complete("saved");
        await parent.WaitAsync(_timeout);
        await f.LayoutAsync();
        f.Host.Dialog!.Content.Should().BeOfType<Button>();
        await f.Session.Navigation.GoBackAsync().WaitAsync(_timeout);
        (await queued.WaitAsync(_timeout)).Should().BeOfType<OverlayResult<bool>.Closed>();
    }

    [AvaloniaFact]
    public async Task AlreadyCancelledChild_NeverBuildsOrReplacesTheParent()
    {
        // Arrange
        await using var f = new ModalDismissalFixture();
        var parent = f.Show(ModalPresentation.Dialog);
        await f.LayoutAsync();
        var calls = 0;

        // Act
        var result = await f.Context!.ShowChildAsync<int, bool>(1, _ => ++calls,
            new CancellationToken(canceled: true)).WaitAsync(_timeout);

        // Assert
        result.Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.Cancelled));
        calls.Should().Be(0);
        f.Host.Dialog!.Content.Should().BeSameAs(f.Editor);
        parent.IsCompleted.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Child_UnsupportedOrStaleOwner_DoesNotInvokeFactory()
    {
        // Arrange
        await using var f = new ModalDismissalFixture();
        var parent = f.Show(ModalPresentation.Dialog);
        await f.LayoutAsync();
        var calls = 0;
        var owner = f.Context!;

        // Act
        var rejected = await owner.ShowChildAsync<int, bool>(1, _ => ++calls,
            ModalPresentation.BottomSheet, ParentModalVisibility.KeepVisible).WaitAsync(_timeout);
        owner.Complete("saved");
        await parent.WaitAsync(_timeout);
        var closed = await owner.ShowChildAsync<int, bool>(1, _ => ++calls).WaitAsync(_timeout);

        // Assert
        rejected.Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.UnsupportedPresentation));
        closed.Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.OwnerClosed));
        calls.Should().Be(0);
    }
}
