namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Session;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;
using global::AppShell.Avalonia.Tests.Overlays.Toasts.Stack.Support;

public sealed class RegionOverlayTests
{
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ToastTimer_PrefersCallAndPolicyThenRegionAndWindowDefaults(bool setRegionDuration)
    {
        // Arrange
        var clock = new ManualClock();
        var windowDuration = TimeSpan.FromSeconds(30);
        var regionDuration = TimeSpan.FromSeconds(20);
        var policyDuration = TimeSpan.FromSeconds(10);
        var explicitDuration = TimeSpan.FromSeconds(5);
        await using var session = new AppShellSession(clock) { DefaultToastDuration = windowDuration };
        await using var f = new RegionFixture();
        f.Window.Shell.Session = session;
        var reader = setRegionDuration
            ? new NavigationRegion { DefaultToastDuration = regionDuration }
            : new NavigationRegion();
        var navigationHost = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(navigationHost, reader);
        var local = new AppShellOverlayHost
        {
            Region = reader,
            Content = navigationHost,
            Theme = f.Window.Host.Theme,
            Height = 290,
            ToastStackPolicy = ToastStackPolicies.Custom(
                static (snapshot, _) => new(snapshot.Items.Select(item => item.Id).ToArray(), []),
                appliesTo: static toast => toast.Content is "policy" or "explicit",
                defaultDuration: policyDuration)
        };
        f.Layout.Children.Add(local);
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);
        using var cancel = new CancellationTokenSource();

        // Act
        var fallback = reader.Toasts.ShowAsync("fallback", cancellationToken: cancel.Token);
        var policy = reader.Toasts.ShowAsync("policy", cancellationToken: cancel.Token);
        var explicitTime = reader.Toasts.ShowAsync("explicit", explicitDuration, cancel.Token);
        Dispatcher.UIThread.RunJobs();

        // Assert
        var fallbackDuration = setRegionDuration ? regionDuration : windowDuration;
        reader.DefaultToastDuration.Should().Be(fallbackDuration);
        clock.Timers.Select(timer => timer.Delay).Should().Equal(fallbackDuration, policyDuration, explicitDuration);

        await cancel.CancelAsync();
        await Task.WhenAll(fallback, policy, explicitTime).WaitAsync(RegionFixture.Timeout);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(2147483648L)]
    public void DefaultToastDuration_InvalidDurationIsRejected(long milliseconds)
    {
        // Arrange
        var duration = TimeSpan.FromMilliseconds(milliseconds);

        // Act
        Action configure = () => _ = new NavigationRegion { DefaultToastDuration = duration };

        // Assert
        configure.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("value");
    }

    [AvaloniaFact]
    public async Task ToastTimer_UsesCurrentWindowClockAndDefaultAfterSessionSwitch()
    {
        // Arrange
        var firstClock = new ManualClock();
        var secondClock = new ManualClock();
        var firstDuration = TimeSpan.FromSeconds(30);
        var secondDuration = TimeSpan.FromSeconds(40);
        await using var firstSession = new AppShellSession(firstClock) { DefaultToastDuration = firstDuration };
        await using var secondSession = new AppShellSession(secondClock) { DefaultToastDuration = secondDuration };
        await using var f = new RegionFixture();
        f.Window.Shell.Session = firstSession;
        f.Layout.Children.Remove(f.Host);
        var local = new AppShellOverlayHost
        {
            Region = f.Reader,
            Content = f.Host,
            Theme = f.Window.Host.Theme,
            Height = 290
        };
        f.Layout.Children.Add(local);
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);
        using var cancel = new CancellationTokenSource();

        // Act
        var before = f.Reader.Toasts.ShowAsync("before", cancellationToken: cancel.Token);
        Dispatcher.UIThread.RunJobs();

        // Assert
        var firstTimer = firstClock.Timers.Should().ContainSingle().Which;
        firstTimer.Delay.Should().Be(firstDuration);
        var elapsed = TimeSpan.FromSeconds(3);
        firstClock.Advance(elapsed);
        local.MaxVisibleToasts = 0;
        firstTimer.IsDisposed.Should().BeTrue();
        local.MaxVisibleToasts = 1;
        firstClock.Timers.Select(timer => timer.Delay).Should().Equal(firstDuration, firstDuration - elapsed);

        // Act
        f.Window.Shell.Session = secondSession;
        local.MaxVisibleToasts = 2;
        var after = f.Reader.Toasts.ShowAsync("after", cancellationToken: cancel.Token);
        Dispatcher.UIThread.RunJobs();

        // Assert
        secondClock.Timers.Should().ContainSingle().Which.Delay.Should().Be(secondDuration);
        firstClock.Timers.Should().HaveCount(2);

        await cancel.CancelAsync();
        await Task.WhenAll(before, after).WaitAsync(RegionFixture.Timeout);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Back_RegionPopupOrSheet_DismissesLocallyAndLeavesToastAndPage(bool popup)
    {
        // Arrange
        await using var f = new RegionFixture();
        f.Layout.Children.Remove(f.Host);
        var local = new AppShellOverlayHost
        {
            Region = f.Reader,
            Content = f.Host,
            Theme = f.Window.Host.Theme,
            Height = 290
        };
        f.Layout.Children.Add(local);
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);
        var anchor = new Button { Content = "Anchor" };
        var key = new PopupAnchorId("region-anchor");
        AppShellOverlayHost.SetPopupAnchor(anchor, key);
        await f.Reader.PushAsync(new ShellPageRequest(anchor)).WaitAsync(RegionFixture.Timeout);
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);
        using var cancel = new CancellationTokenSource();
        var toast = f.Reader.Toasts.ShowAsync("message", TimeSpan.FromMinutes(1), cancel.Token);
        var overlay = popup
            ? f.Reader.Popups.ShowAsync<int, string>(key, 8,
                context => new TextBlock { Text = context.Input.ToString() })
            : f.Reader.BottomSheets.ShowAsync<int, string>(8,
                context => new TextBlock { Text = context.Input.ToString() });
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);
        local.Toasts.Should().ContainSingle();
        f.Window.Host.Toasts.Should().BeEmpty();
        overlay.IsCompleted.Should().BeFalse();
        f.Window.Host.HasModal.Should().BeFalse();

        // Act
        var result = await f.Root.GoBackAsync().WaitAsync(RegionFixture.Timeout);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        (await overlay.WaitAsync(RegionFixture.Timeout)).Should().BeOfType<OverlayResult<string>.Closed>()
            .Which.Reason.Should().Be(OverlayDismissal.Dismissed);
        f.Host.StackDepth.Should().Be(1);
        toast.IsCompleted.Should().BeFalse();
        await cancel.CancelAsync();
        (await toast.WaitAsync(RegionFixture.Timeout)).Should().Be(OverlayDismissal.Cancelled);
    }
}
