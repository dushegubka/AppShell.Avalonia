namespace AppShell.Avalonia.Tests.Navigation.Guards;

using global::AppShell.Avalonia.Tests.Navigation.Guards.Support;
using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;

public sealed class PageLeaveCancellationTests
{
    [AvaloniaFact]
    public async Task Back_WhenWindowClosesDuringDeferral_CancelsRequest()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new PageLeaveCommandFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);

        // Act
        var back = fixture.Section.PopAsync();
        var answer = await command.GetAnswerAsync(back);
        fixture.Window.Close();

        // Assert
        command.CurrentCancellationToken.IsCancellationRequested.Should().BeTrue();
        (await back).Should().BeNull();
        answer(true);
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);
    }

    [AvaloniaFact]
    public async Task Back_WhenBoundCommandIsReplaced_IgnoresPreviousPendingAnswer()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new PageLeaveCommandFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);

        // Act
        var first = fixture.Section.PopAsync();
        var staleAnswer = await command.GetAnswerAsync(first);
        fixture.Editor.LeaveCommand = new TestCommand(request => request.Allow());

        // Assert
        command.CurrentCancellationToken.IsCancellationRequested.Should().BeTrue();
        (await first).Should().BeNull();
        staleAnswer(true);
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);

        // Act
        await fixture.Section.PopAsync();

        // Assert
        fixture.Section.CurrentPage.Should().BeSameAs(fixture.Root);
    }

    [AvaloniaFact]
    public async Task GoBackAsync_WhenCallerCancelsDeferral_PreservesPage()
    {
        // Arrange
        var command = new DeferredCommand();
        using var cancellation = new CancellationTokenSource();
        await using var fixture = new PageLeaveCommandFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);

        // Act
        var back = fixture.Session.Navigation.GoBackAsync(cancellation.Token);
        var answer = await command.GetAnswerAsync(back);
        cancellation.Cancel();

        // Assert
        try
        {
            command.CurrentCancellationToken.IsCancellationRequested.Should().BeTrue();
            await FluentActions.Awaiting(() => back).Should().ThrowAsync<OperationCanceledException>();
            fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);
        }
        finally
        {
            answer(false);
        }
    }

    [AvaloniaFact]
    public async Task Back_WhenSessionEndsDuringDeferral_PreservesPage()
    {
        // Arrange
        var command = new DeferredCommand();
        await using var fixture = new PageLeaveCommandFixture(command);
        await fixture.Section.PushAsync(fixture.Editor);

        // Act
        var back = fixture.Section.PopAsync();
        var answer = await command.GetAnswerAsync(back);
        await fixture.Session.DisposeAsync();

        // Assert
        try
        {
            command.CurrentCancellationToken.IsCancellationRequested.Should().BeTrue();
            (await back).Should().BeNull();
            fixture.Section.CurrentPage.Should().BeSameAs(fixture.Editor);
        }
        finally
        {
            answer(false);
        }
    }
}
