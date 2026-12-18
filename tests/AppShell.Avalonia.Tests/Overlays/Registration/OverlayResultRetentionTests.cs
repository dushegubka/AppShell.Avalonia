namespace AppShell.Avalonia.Tests.Overlays.Registration;

using System.Windows.Input;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class OverlayResultRetentionTests
{
    [AvaloniaFact]
    public async Task Complete_RetainedFormContext_ReleasesGuardAndReturnedData()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var probe = new CollectionProbe();

        // Act
        var context = await CompleteAsync(fixture, probe).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        context.Input.Should().Be(17);
        context.Complete(new object());
        fixture.Host.HasDialog.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task Complete_RetainedDismissCommand_ReleasesReturnedData()
    {
        // Arrange
        await using var fixture = new PageScopeNavigationFixture();
        var probe = new CollectionProbe();

        // Act
        var command = await CaptureCommandAsync(fixture, probe).WaitAsync(PageScopeNavigationFixture.Timeout);

        // Assert
        await probe.VerifyReleasedAsync();
        command.Execute(null);
        fixture.Host.HasDialog.Should().BeFalse();
    }

    private static async Task<ICommand> CaptureCommandAsync(PageScopeNavigationFixture fixture, CollectionProbe probe)
    {
        var created =
            new TaskCompletionSource<OverlayContext<int, object>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = fixture.Session.Dialogs.ShowAsync<int, object>(17, context =>
        {
            created.SetResult(context);
            return context.Input;
        });
        var context = await created.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
        var command = fixture.Host.Dialog!.DismissCommand;
        var result = new object();
        probe.Watch(result);
        context.Complete(result);
        (await pending).Should().BeOfType<OverlayResult<object>.Completed>().Which.Value.Should().BeSameAs(result);
        return command;
    }

    private static async Task<OverlayContext<int, object>> CompleteAsync(PageScopeNavigationFixture fixture,
        CollectionProbe probe)
    {
        var created =
            new TaskCompletionSource<OverlayContext<int, object>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = fixture.Session.Dialogs.ShowAsync<int, object>(17, context =>
        {
            var editor = new TextBox();
            probe.Watch(editor);
            context.Dismissal!.CanDismissAsync = _ => ValueTask.FromResult(string.IsNullOrEmpty(editor.Text));
            created.SetResult(context);
            return editor;
        });
        var context = await created.Task.WaitAsync(PageScopeNavigationFixture.Timeout);
        var result = new object();
        probe.Watch(result);
        context.Complete(result);
        (await pending).Should().BeOfType<OverlayResult<object>.Completed>().Which.Value.Should().BeSameAs(result);
        return context;
    }
}
