namespace AppShell.Avalonia.Tests.Overlays.Sheets;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Input;
using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Sheets.Support;

public sealed class ModalGuardTests
{
    [AvaloniaFact]
    public async Task DrawerClose_WaitsForTheGuardAndKeepsTheSameFormOnRefusal()
    {
        await using var fixture = new BottomSheetFixture();
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempts = 0;
        var editor = new TextBox { Text = "draft" };
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, context =>
        {
            context.Dismissal!.CanDismissAsync = async _ =>
            {
                if (++attempts != 1)
                {
                    return true;
                }

                started.TrySetResult();
                return await decision.Task;
            };
            return editor;
        });
        await fixture.LayoutAsync();

        fixture.Drawer.IsOpen = false;
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        fixture.Drawer.IsOpen.Should().BeTrue();
        sheet.IsCompleted.Should().BeFalse();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        attempts.Should().Be(1);

        decision.SetResult(false);
        await fixture.LayoutAsync();
        fixture.Drawer.IsOpen.Should().BeTrue();
        fixture.Host.BottomSheet!.Content.Should().BeSameAs(editor);
        editor.Text.Should().Be("draft");

        fixture.Drawer.IsOpen = false;
        (await sheet.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        attempts.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Escape_CanConfirmAboveTheGuardedDialogBeforeTheRegularQueue()
    {
        await using var fixture = new BottomSheetFixture();
        var editor = new TextBox { Text = "draft" };
        var declined = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var shown = fixture.Session.Dialogs.ShowAsync<int, string>(1, context =>
        {
            context.Dismissal!.CanDismissAsync = async request =>
            {
                var confirmed = await request.ConfirmAsync("Discard draft?");
                if (!confirmed)
                {
                    declined.TrySetResult();
                }

                return confirmed;
            };
            return editor;
        });
        var queued = fixture.Session.Dialogs.ShowAsync<int, string>(2, static _ => "queued");
        await fixture.LayoutAsync();

        fixture.Host.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });
        await fixture.LayoutAsync();

        var confirmation = fixture.Host.Dialog!.Content.Should().BeOfType<ConfirmationPrompt>().Which;
        confirmation.CancelCommand.Execute(null);
        await declined.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await fixture.LayoutAsync();

        fixture.Host.Dialog!.Content.Should().BeSameAs(editor);
        fixture.Window.FocusManager!.GetFocusedElement().Should().BeSameAs(editor);
        editor.Text.Should().Be("draft");
        shown.IsCompleted.Should().BeFalse();
        queued.IsCompleted.Should().BeFalse();

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.LayoutAsync();
        ((ConfirmationPrompt)fixture.Host.Dialog!.Content).ConfirmCommand.Execute(null);
        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
        fixture.Host.Dialog!.Content.Should().Be("queued");
    }

    [AvaloniaFact]
    public async Task CancelChecksTheGuardButCompletingTheFormReturnsItsValue()
    {
        await using var fixture = new BottomSheetFixture();
        OverlayContext<int, string>? form = null;
        var attempted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var shown = fixture.Session.Dialogs.ShowAsync<int, string>(1, context =>
        {
            form = context;
            context.Dismissal!.CanDismissAsync = _ =>
            {
                attempted.TrySetResult();
                return ValueTask.FromResult(false);
            };
            return "draft";
        });
        await fixture.LayoutAsync();

        form!.Cancel();
        await attempted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        shown.IsCompleted.Should().BeFalse();
        form.Complete("saved");

        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should().Be(new OverlayResult<string>.Completed("saved"));
    }

    [AvaloniaFact]
    public async Task AFailedGuardKeepsTheFormOpenAndAllowsAnotherAttempt()
    {
        await using var fixture = new BottomSheetFixture();
        var attempts = 0;
        var shown = fixture.Session.Dialogs.ShowAsync<int, string>(1, context =>
        {
            context.Dismissal!.CanDismissAsync = _ => ++attempts == 1
                ? throw new InvalidOperationException()
                : ValueTask.FromResult(true);
            return "draft";
        });
        await fixture.LayoutAsync();

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        await fixture.LayoutAsync();

        shown.IsCompleted.Should().BeFalse();
        fixture.Host.Dialog!.Content.Should().Be("draft");

        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        (await shown.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.Dismissed));
    }

    [AvaloniaFact]
    public async Task ClosingTheWindow_CancelsThePendingGuardAndClosesItsForm()
    {
        await using var fixture = new BottomSheetFixture();
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var sheet = fixture.Session.BottomSheets.ShowAsync<int, string>(1, context =>
        {
            context.Dismissal!.CanDismissAsync = async request =>
            {
                using var callback =
                    request.CancellationToken.Register(static () => throw new InvalidOperationException());
                started.TrySetResult(request.CancellationToken);
                return await request.ConfirmAsync("Discard draft?");
            };
            return new TextBox { Text = "draft" };
        });

        await fixture.LayoutAsync();
        (await fixture.Session.Navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
        var token = await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await fixture.LayoutAsync();
        fixture.Host.Dialog!.Content.Should().BeOfType<ConfirmationPrompt>();

        fixture.Window.Close();

        token.IsCancellationRequested.Should().BeTrue();
        (await sheet.WaitAsync(TimeSpan.FromSeconds(5))).Should()
            .Be(new OverlayResult<string>.Closed(OverlayDismissal.HostClosed));
        fixture.Host.HasModal.Should().BeFalse();
    }
}
