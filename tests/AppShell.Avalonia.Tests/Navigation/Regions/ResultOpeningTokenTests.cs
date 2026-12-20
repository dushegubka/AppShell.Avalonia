namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Results;

public sealed class ResultOpeningTokenTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CancelledBeforeOpening_DoesNotChangeEitherStack(bool waitForResult)
    {
        // Arrange
        await using var f = new RegionFixture();
        IPageResultNavigator pages = f.Reader;
        var root = f.Window.Section.CurrentPage;
        var token = new CancellationToken(canceled: true);

        // Act
        Func<Task> open = () => waitForResult
            ? pages.PushForResultAsync(AppShellPages.RegionPicker, 4, token).WaitAsync(RegionFixture.Timeout)
            : pages.PushAsync(AppShellPages.RegionPicker, 4, token).WaitAsync(RegionFixture.Timeout);

        // Assert
        var failure = await open.Should().ThrowAsync<OperationCanceledException>();
        failure.Which.CancellationToken.Should().Be(token);
        f.Host.StackDepth.Should().Be(0);
        f.Window.Section.CurrentPage.Should().BeSameAs(root);
    }

    [AvaloniaFact]
    public async Task EmptyRegion_ResultPageNeedsAReturnDestination()
    {
        // Arrange
        await using var f = new RegionFixture();
        var token = TestContext.Current.CancellationToken;

        // Act
        var status = await f.Reader.PushAsync(AppShellPages.RegionPicker, 1, token).WaitAsync(RegionFixture.Timeout);
        var result = await f.Reader.PushForResultAsync(AppShellPages.RegionPicker, 2, token)
            .WaitAsync(RegionFixture.Timeout);

        // Assert
        status.Should().Be(NavigationResult.NoHistory);
        result.Should().Be(new ShellPageResult<string>.NotOpened(NavigationResult.NoHistory));
        f.Host.StackDepth.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task CancelledAfterOpening_StillReturnsTypedResultToTheSameRegion()
    {
        // Arrange
        await using var f = new RegionFixture();
        using var opening = new CancellationTokenSource();
        var first = await f.Reader.PushAsync(AppShellPages.RegionMessage, 1, opening.Token)
            .WaitAsync(RegionFixture.Timeout);
        first.Should().Be(NavigationResult.Completed);
        var previous = f.Host.CurrentPage;
        var pushed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Host.Pushed += (_, _) => pushed.TrySetResult();

        // Act
        var pending = f.Reader.PushForResultAsync(AppShellPages.RegionPicker, 2, opening.Token);
        await pushed.Task.WaitAsync(RegionFixture.Timeout);
        opening.Cancel();
        var picker = f.Host.CurrentPage!.DataContext.Should().BeOfType<RegionPickerViewModel>().Which;
        var close = await picker.Context.CompleteAsync("selected").WaitAsync(RegionFixture.Timeout);
        var result = await pending.WaitAsync(RegionFixture.Timeout);

        // Assert
        picker.Context.Input.Should().Be(2);
        close.Should().Be(NavigationResult.Completed);
        result.Should().Be(new ShellPageResult<string>.Completed("selected"));
        f.Host.CurrentPage.Should().BeSameAs(previous);
    }
}
