namespace AppShell.Avalonia.Tests.Navigation.Lifetimes;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Tests.Navigation.Windows.Support;

public sealed class NavigationStressTests
{
    [AvaloniaFact(Timeout = 90000)]
    [Trait("Category", "Stress")]
    public async Task RepeatedWindowAndPageChurn_ReleasesPagesSubscribersAndWindowSessions()
    {
        // Arrange
        const int Windows = 8;
        const int Cycles = 125;
        var probe = new CollectionProbe();
        var target = ShellPageTarget.Create(_ => new WindowResource(),
            viewModel => new ContentPage { DataContext = viewModel });
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var token = limit.Token;

        // Act
        for (var index = 0; index < Windows; index++)
        {
            await ExerciseWindowAsync(probe, target, Cycles, token).WaitAsync(token);
        }

        // Assert
        await probe.VerifyReleasedAsync().WaitAsync(token);
        GC.KeepAlive(target);
    }

    private static async Task ExerciseWindowAsync(CollectionProbe probe, ShellPageTarget target, int cycles,
        CancellationToken token)
    {
        await using var fixture = new PageScopeNavigationFixture();
        probe.Watch(fixture.Window);
        probe.Watch(fixture.Shell);
        probe.Watch(fixture.Session);
        var pages = new CollectionProbe();
        await ExercisePagesAsync(fixture, pages, target, cycles, token).WaitAsync(token);
        await pages.VerifyReleasedAsync().WaitAsync(token);
        fixture.Window.IsVisible.Should().BeTrue();
    }

    private static async Task ExercisePagesAsync(PageScopeNavigationFixture fixture, CollectionProbe probe,
        ShellPageTarget target, int cycles, CancellationToken token)
    {
        var navigation = fixture.Session.Navigation;
        for (var index = 0; index < cycles; index++)
        {
            var result = await navigation.PushAsync(target, token).WaitAsync(token);
            result.Should().Be(NavigationResult.Completed);
            var page = fixture.Section.CurrentPage!;
            var viewModel = page.DataContext.Should().BeOfType<WindowResource>().Which;
            var lifecycle = new ShellLifecycle();
            var subscriber = new object();
            lifecycle.Subscribe<PagePopped>(navigation.NavigationEvents, _ => GC.KeepAlive(subscriber));
            AppShell.SetLifecycle(page, lifecycle);
            probe.Watch(page);
            probe.Watch(viewModel);
            probe.Watch(lifecycle);
            probe.Watch(subscriber);

            (await navigation.GoBackAsync(token).WaitAsync(token)).Should().Be(NavigationResult.Completed);
            await fixture.Session.WhenPagesReleasedAsync().WaitAsync(token);
            fixture.Section.StackDepth.Should().Be(1);
            viewModel.Disposals.Should().Be(1);
            lifecycle.IsRemoved.Should().BeTrue();
        }
    }
}
