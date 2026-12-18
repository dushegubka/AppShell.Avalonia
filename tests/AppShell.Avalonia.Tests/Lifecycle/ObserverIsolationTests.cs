namespace AppShell.Avalonia.Tests.Lifecycle;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;

public sealed class ObserverIsolationTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task PresentationObserverThrows_TransitionAndLaterObserversStillSucceed()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var key = new global::AppShell.Avalonia.Overlays.Toasts.ToastKey("transfer");
        _ = f.Session.Toasts.ShowAsync(key, "start");
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var item = f.Host.Toasts.Single();
        var updates = 0;
        item.PropertyChanged += (_, _) => throw new FormatException();
        item.PropertyChanged += (_, _) => updates++;

        // Act
        var updated = await f.Session.Toasts.UpdateAsync(key, "ready").WaitAsync(_timeout);

        // Assert
        updated.Should().BeTrue();
        updates.Should().Be(1);
        item.Content.Should().Be("ready");
    }

    [Fact]
    public void PaneObserversThrow_SelectionAndBackStillWork()
    {
        // Arrange
        var group = new global::AppShell.Avalonia.Navigation.Panes.PaneGroup();
        var detail = group.Add(600);
        var notifications = 0;
        detail.PropertyChanged += (_, _) => throw new FormatException();
        detail.PropertyChanged += (_, _) => notifications++;
        group.BackCommand.CanExecuteChanged += (_, _) => throw new FormatException();

        // Act
        detail.Select();
        group.BackCommand.Execute(null);

        // Assert
        group.Primary.IsSelected.Should().BeTrue();
        notifications.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task ObserverFailures_OtherBindingsAndCommandsStillUpdate()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var life = new ShellLifecycle();
        var op = LifecycleOperation.Once(static _ => Task.CompletedTask);
        life.Add(op);
        var states = 0;
        var operations = 0;
        var commands = 0;
        life.PropertyChanged += (_, _) => throw new FormatException();
        life.PropertyChanged += (_, _) => states++;
        op.PropertyChanged += (_, _) => throw new FormatException();
        op.PropertyChanged += (_, _) => operations++;
        op.RestartCommand.CanExecuteChanged += (_, _) => throw new FormatException();
        op.RestartCommand.CanExecuteChanged += (_, _) => commands++;

        // Act
        AppShell.SetLifecycle(f.Section, life);
        await op.WaitAsync().WaitAsync(_timeout);

        // Assert
        states.Should().BePositive();
        operations.Should().BePositive();
        commands.Should().BePositive();
    }

    [AvaloniaFact]
    public async Task NavigationChanged_PublicNavigatorIsTheSender()
    {
        // Arrange
        await using var f = new PageScopeNavigationFixture();
        var nav = f.Session.Navigation;
        object? sender = null;
        nav.Changed += (value, _) => sender = value;

        // Act
        await nav.PushAsync(new ShellPageRequest("detail")).WaitAsync(_timeout);

        // Assert
        sender.Should().BeSameAs(nav);
    }
}
