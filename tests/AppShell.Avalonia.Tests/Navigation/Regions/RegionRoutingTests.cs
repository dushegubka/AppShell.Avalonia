namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using global::AppShell.Avalonia.Lifecycle;
using global::Avalonia.Threading;

public sealed class RegionRoutingTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Back_FocusOrPointer_PopsLastInteractedStack(bool keyboard)
    {
        // Arrange
        await using var f = new RegionFixture();
        var other = new NavigationRegion();
        var host = new NavigationPage { PageTransition = null };
        f.Mount(other, host);
        f.Host.Height = 125;
        var button = new Button { Content = "Focus", Focusable = keyboard };
        await f.Reader.PushAsync(new ShellPageRequest("one")).WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest(button));
        await other.PushAsync(new ShellPageRequest("two"));
        await other.PushAsync(new ShellPageRequest("details"));
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);

        // Act
        if (keyboard)
        {
            button.Focus().Should().BeTrue();
        }
        else
        {
            var window = f.Window.Window;
            var point = button.TranslatePoint(new Point(8, 8), window)!.Value;
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            button.IsFocused.Should().BeFalse();
        }

        var result = await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        f.Host.StackDepth.Should().Be(1);
        host.StackDepth.Should().Be(2);
    }

    [AvaloniaFact]
    public async Task HideParent_VisibleHostsOnly_UpdatesBackAndLifecycle()
    {
        // Arrange
        await using var f = new RegionFixture();
        var page = new ContentPage();
        var lifecycle = new ShellLifecycle();
        AppShell.SetLifecycle(page, lifecycle);
        await f.Reader.PushViewModelAsync("first").WaitAsync(RegionFixture.Timeout);
        await f.Reader.PushAsync(new ShellPageRequest(page));
        f.Root.CanGoBack.Should().BeTrue();

        // Act
        f.Layout.IsVisible = false;
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);

        // Assert
        f.Root.CanGoBack.Should().BeFalse();
        lifecycle.IsActive.Should().BeFalse();
        lifecycle.IsRemoved.Should().BeFalse();
        f.Layout.IsVisible = true;
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);
        lifecycle.IsActive.Should().BeTrue();
        f.Root.CanGoBack.Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task Replace_ParentGuardPending_CannotSilentlyRemoveNewChild()
    {
        // Arrange
        await using var f = new RegionFixture();
        var owner = f.Window.Section.CurrentPage!;
        await f.Reader.PushViewModelAsync("one").WaitAsync(RegionFixture.Timeout);
        var waiting = new TaskCompletionSource<global::AppShell.Avalonia.Navigation.Guards.PageLeaveRequest>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        IDisposable? pending = null;
        AppShell.SetCanLeaveCommand(owner, new SectionLeaveCommand(request =>
        {
            pending = request.GetDeferral();
            waiting.SetResult(request);
        }));
        var replacing = f.Root.ReplaceStackAsync(new ShellPageRequest("next"));
        var gate = await waiting.Task.WaitAsync(RegionFixture.Timeout);

        // Act
        var opened = await f.Reader.PushAsync(new ShellPageRequest("draft")).WaitAsync(RegionFixture.Timeout);
        gate.Allow();
        pending?.Dispose();
        var outcome = await replacing.WaitAsync(RegionFixture.Timeout);

        // Assert
        opened.Should().Be(NavigationResult.Rejected);
        outcome.Should().Be(NavigationResult.Completed);
        f.Root.Current.CurrentContent.Should().Be("next");
    }
}
