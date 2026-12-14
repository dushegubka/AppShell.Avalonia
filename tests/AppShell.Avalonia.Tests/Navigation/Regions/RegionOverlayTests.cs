namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class RegionOverlayTests
{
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
            Session = f.Reader.Session,
            Content = f.Host,
            Theme = f.Window.Host.Theme,
            Height = 290
        };
        f.Layout.Children.Add(local);
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);
        var anchor = new Button { Content = "Anchor" };
        var key = new PopupAnchorId("region-anchor");
        AppShellOverlayHost.SetPopupAnchor(anchor, key.Value);
        await f.Reader.PushAsync(new ShellPageRequest(anchor)).WaitAsync(RegionFixture.Timeout);
        await Dispatcher.UIThread.InvokeAsync(f.Window.Window.UpdateLayout, DispatcherPriority.Background);
        using var cancel = new CancellationTokenSource();
        var toast = f.Reader.Session.Toasts.Show("message", TimeSpan.FromMinutes(1), cancel.Token);
        var overlay = popup
            ? f.Reader.Session.Popups.ShowAsync<int, string>(key, 8,
                context => new TextBlock { Text = context.Input.ToString() })
            : f.Reader.Session.BottomSheets.ShowAsync<int, string>(8,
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
