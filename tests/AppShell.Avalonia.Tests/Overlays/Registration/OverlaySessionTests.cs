namespace AppShell.Avalonia.Tests.Overlays.Registration;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;
using Microsoft.Extensions.DependencyInjection;

public sealed class OverlaySessionTests
{
    [AvaloniaFact]
    public async Task OverlayRegisteredBeforeShell_SimultaneousWindows_ResolveTheirOwnNavigatorAndInput()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(5);
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var opened = new Dictionary<int, (INavigator Navigator, OverlayContext<int, bool> Context)>();
        await using var services = new ServiceCollection()
            .AddAppShellOverlay<object, Border, int, bool>((provider, _) =>
            {
                var context = provider.GetRequiredService<OverlayContext<int, bool>>();
                opened.Add(context.Input, (provider.GetRequiredService<INavigator>(), context));
                if (opened.Count == 2)
                {
                    ready.TrySetResult();
                }

                return new Border();
            })
            .AddAppShell().BuildServiceProvider(validateScopes: true);
        await using var first = new GeneratedOverlayFixture(services, withNavigation: true);
        await using var second = new GeneratedOverlayFixture(services, withNavigation: true);
        var target = new ShellOverlayTarget<int, bool>(typeof(Border));

        // Act
        var left = first.Session.Dialogs.ShowAsync(target, 1);
        var right = second.Session.Dialogs.ShowAsync(target, 2);
        await ready.Task.WaitAsync(timeout);

        // Assert
        opened[1].Navigator.Should().BeSameAs(first.Session.Navigation);
        opened[2].Navigator.Should().BeSameAs(second.Session.Navigation);
        opened[2].Context.Complete(false);
        await right.WaitAsync(timeout);
        left.IsCompleted.Should().BeFalse();
        opened[1].Context.Complete(true);
        await left.WaitAsync(timeout);
    }

    [AvaloniaFact]
    public async Task DialogScope_UsesWindowSessionUntilClosedWithoutOwningIt()
    {
        // Arrange
        var timeout = TimeSpan.FromSeconds(5);
        var ready = new TaskCompletionSource<OverlayContext<int, bool>>(TaskCreationOptions
            .RunContinuationsAsynchronously);
        await using var services = new ServiceCollection().AddAppShell()
            .AddAppShellOverlay<AppShellSession, Border, int, bool>((provider, session) =>
            {
                ready.SetResult(provider.GetRequiredService<OverlayContext<int, bool>>());
                return new Border { DataContext = session };
            }).BuildServiceProvider(validateScopes: true);
        await using var window = new GeneratedOverlayFixture(services, withNavigation: true);
        var target = new ShellOverlayTarget<int, bool>(typeof(Border));

        // Act
        var shown = window.Session.Dialogs.ShowAsync(target, 42);
        var context = await ready.Task.WaitAsync(timeout);
        var content = window.Host.Dialog!.Content.Should().BeOfType<Border>().Which;
        var owner = content.DataContext.Should().BeOfType<AppShellSession>().Which;
        context.Complete(true);
        await shown.WaitAsync(timeout);

        // Assert
        owner.Navigation.Should().BeSameAs(window.Session.Navigation);
        var next = await window.Session.Navigation.PushAsync(new ShellPageRequest("after")).WaitAsync(timeout);
        next.Should().Be(NavigationResult.Completed);
    }
}
