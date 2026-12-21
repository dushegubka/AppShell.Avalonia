namespace AppShell.Avalonia.Tests.Lifecycle;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Regions;

public sealed class LifecycleReleaseTests
{
    [AvaloniaFact]
    public async Task AssignLifecycle_AlreadyVisibleRegionPage_RunsAndReplacesImmediately()
    {
        // Arrange
        await using var f = new RegionFixture();
        var page = new ContentPage();
        await f.Reader.PushAsync(new ShellPageRequest(page)).WaitAsync(RegionFixture.Timeout);
        var calls = 0;
        var first = new ShellLifecycle();
        var second = new ShellLifecycle();
        first.Once(Run);
        second.Once(Run);

        // Act
        AppShell.SetLifecycle(page, first);
        var afterAssignment = calls;
        AppShell.SetLifecycle(page, second);
        AppShell.SetLifecycle(page, null);

        // Assert
        afterAssignment.Should().Be(1);
        calls.Should().Be(2);
        first.IsRemoved.Should().BeTrue();
        second.IsRemoved.Should().BeTrue();
        f.Host.CurrentPage.Should().BeSameAs(page);

        Task Run(CancellationToken _)
        {
            calls++;
            return Task.CompletedTask;
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WaitForRelease_FromRemovedPage_RejectsOnlyOwnDrain(bool local)
    {
        // Arrange
        await using var f = new RegionFixture();
        var window = f.Window.Session;
        var reader = f.Reader;
        if (local)
        {
            await reader.PushAsync(new ShellPageRequest("root")).WaitAsync(RegionFixture.Timeout);
        }

        var nav = local ? reader : f.Root;
        var begin = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var outcome = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var life = new ShellLifecycle();
        var page = new ContentPage();
        life.Once(async _ =>
        {
            try
            {
                await begin.Task.WaitAsync(RegionFixture.Timeout);
                (await nav.GoBackAsync().WaitAsync(RegionFixture.Timeout)).Should().Be(NavigationResult.Completed);
                var other = local ? window.WhenPagesReleasedAsync() : reader.WhenPagesReleasedAsync();
                await other.WaitAsync(RegionFixture.Timeout);
                var own = local ? reader.WhenPagesReleasedAsync() : window.WhenPagesReleasedAsync();
                if (own.IsCompleted)
                {
                    await own;
                }

                outcome.TrySetResult(null);
            }
            catch (Exception error)
            {
                outcome.TrySetResult(error);
            }
        });
        AppShell.SetLifecycle(page, life);
        await nav.PushAsync(new ShellPageRequest(page)).WaitAsync(RegionFixture.Timeout);

        // Act
        begin.SetResult();
        var failure = await outcome.Task.WaitAsync(RegionFixture.Timeout);

        // Assert
        failure.Should().BeOfType<InvalidOperationException>();
        life.IsRemoved.Should().BeTrue();
        await window.WhenPagesReleasedAsync().WaitAsync(RegionFixture.Timeout);
        await reader.WhenPagesReleasedAsync().WaitAsync(RegionFixture.Timeout);
    }
}
