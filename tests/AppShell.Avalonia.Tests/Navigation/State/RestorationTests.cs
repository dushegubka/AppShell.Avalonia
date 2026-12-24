namespace AppShell.Avalonia.Tests.Navigation.State;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.State;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

public sealed class RestorationTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(6);

    [AvaloniaFact]
    public async Task Restore_WhenHistoryAlreadyExists_LeavesCurrentPageUntouched()
    {
        // Arrange
        var codec = new IdentityCodec();
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        await window.Navigation.PushAsync(AppShellPages.FlightStatus, 22).WaitAsync(_timeout);
        var state = await window.Session.CaptureAsync(codec).WaitAsync(_timeout);
        var page = window.Section.CurrentPage;

        // Act
        var result = await window.Session.RestoreAsync(state, codec).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.Rejected);
        window.Section.CurrentPage.Should().BeSameAs(page);
        window.Section.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task Restore_Cancelled_DoesNotOpenAPage()
    {
        // Arrange
        var codec = new IdentityCodec();
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var original = new ShellWindow(services);
        await original.Navigation.PushAsync(AppShellPages.FlightStatus, 22).WaitAsync(_timeout);
        var state = await original.Session.CaptureAsync(codec).WaitAsync(_timeout);
        await using var next = new ShellWindow(services);
        var root = next.Section.CurrentPage;

        // Act
        var session = next.Session;
        Func<Task> restore = () =>
            session.RestoreAsync(state, codec, new CancellationToken(true)).WaitAsync(_timeout);

        // Assert
        await restore.Should().ThrowAsync<OperationCanceledException>();
        next.Section.CurrentPage.Should().BeSameAs(root);
    }

    [AvaloniaFact]
    public async Task Capture_ActiveResultPage_ExcludesItAndDoesNotResolveIt()
    {
        // Arrange
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        await window.Navigation.PushAsync(AppShellPages.FlightStatus, 22).WaitAsync(_timeout);
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        window.Section.Pushed += (_, _) => ready.TrySetResult();
        var pending = window.Navigation.PushForResultAsync(AppShellPages.TicketScanner, "QR");
        await ready.Task.WaitAsync(_timeout);

        // Act
        var state = await window.Session.CaptureAsync(new IdentityCodec()).WaitAsync(_timeout);

        // Assert
        state.Sections["main"].Should().HaveCount(2);
        state.Sections["main"][1].RestoreKey.Should().Be("flight");
        pending.IsCompleted.Should().BeFalse();
        await window.Navigation.GoBackAsync().WaitAsync(_timeout);
        await pending.WaitAsync(_timeout);
    }

    [AvaloniaFact]
    public async Task Restore_NewWindow_RecreatesInputAndDraftAboveExistingRoot()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var codec = new IdentityCodec();
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        NavigationState<object> saved;
        await using (var first = new ShellWindow(services))
        {
            await first.Navigation.PushAsync(AppShellPages.FlightStatus, 422, token).WaitAsync(_timeout);
            var viewModel = first.Section.CurrentPage!.DataContext.Should().BeOfType<FlightStatusViewModel>().Which;
            viewModel.Draft = "notes";
            await first.Navigation.PushAsync(new ShellPageRequest("private"), token).WaitAsync(_timeout);
            await first.Navigation.PushAsync(AppShellPages.FlightStatus, 777, token).WaitAsync(_timeout);
            saved = await first.Session.CaptureAsync(codec, token).WaitAsync(_timeout);
        }

        await using var next = new ShellWindow(services);
        var root = next.Section.CurrentPage;

        // Act
        var result = await next.Session.RestoreAsync(saved, codec, token).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.Completed);
        next.Section.StackDepth.Should().Be(2);
        var restored = next.Section.CurrentPage!.DataContext.Should().BeOfType<FlightStatusViewModel>().Which;
        restored.Navigation.Should().BeSameAs(next.Navigation);
        restored.FlightNumber.Should().Be(422);
        restored.Draft.Should().Be("notes");
        await next.Navigation.GoBackAsync(token).WaitAsync(_timeout);
        next.Section.CurrentPage.Should().BeSameAs(root);
    }

    [AvaloniaFact]
    public async Task Restore_UnknownPage_RejectsBeforeMutatingTheStack()
    {
        // Arrange
        var codec = new IdentityCodec();
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var first = new ShellWindow(services);
        await first.Navigation.PushAsync(AppShellPages.FlightStatus, 22).WaitAsync(_timeout);
        var state = await first.Session.CaptureAsync(codec).WaitAsync(_timeout);
        var stack = state.Sections["main"];
        var invalid = state with
        {
            Sections = new Dictionary<string, IReadOnlyList<PageState<object>>>
            {
                ["main"] = [.. stack, stack[^1] with { RestoreKey = "missing" }]
            }
        };
        await using var next = new ShellWindow(services);
        var original = next.Section.CurrentPage;

        // Act
        var result = await next.Session.RestoreAsync(invalid, codec).WaitAsync(_timeout);

        // Assert
        result.Status.Should().Be(NavigationResult.UnknownPage);
        next.Section.CurrentPage.Should().BeSameAs(original);
        next.Section.StackDepth.Should().Be(1);
    }
}
