namespace AppShell.Avalonia.Tests.Overlays.Registration;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;
using Microsoft.Extensions.DependencyInjection;

public sealed class OverlayReattachmentTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task WaitingRegisteredDialog_CancelAndOverflow_DoNotConstructOrDisposeTheActiveView()
    {
        var probe = new OverlayProbe();
        await using var services = new ServiceCollection().AddSingleton(probe)
            .AddScoped<PickerDependency>().AddAppShell().BuildServiceProvider(true);
        await using var fixture = new GeneratedOverlayFixture(services);
        fixture.Host.MaxPendingModals = 1;
        var dialogs = fixture.Session.Dialogs;
        var target = AppShellOverlays.NumberPicker;
        var first = dialogs.ShowAsync(target, 1);
        var vm = await probe.Opened.Reader.ReadAsync().AsTask().WaitAsync(_timeout);
        using var cancel = new CancellationTokenSource();
        var second = dialogs.ShowAsync(target, 2, cancel.Token);
        var full = await dialogs.ShowAsync(target, 3).WaitAsync(_timeout);
        Assert.Equal(OverlayDismissal.QueueFull, Assert.IsType<OverlayResult<string>.Closed>(full).Reason);

        cancel.Cancel();
        Assert.Equal(OverlayDismissal.Cancelled,
            Assert.IsType<OverlayResult<string>.Closed>(await second.WaitAsync(_timeout)).Reason);
        Assert.False(probe.Opened.Reader.TryRead(out _));
        Assert.False(vm.Dependency.IsDisposed);

        fixture.Window.Content = null;
        Assert.Equal(OverlayDismissal.HostClosed,
            Assert.IsType<OverlayResult<string>.Closed>(await first.WaitAsync(_timeout)).Reason);
        Assert.True(vm.Dependency.IsDisposed);
    }

    [AvaloniaFact]
    public async Task ReattachAfterAdmission_DoesNotOpenOldQueuedDialogOrCreateItsScope()
    {
        var probe = new OverlayProbe();
        await using var services = new ServiceCollection().AddSingleton(probe)
            .AddScoped<PickerDependency>().AddAppShell().BuildServiceProvider(true);
        await using var fixture = new GeneratedOverlayFixture(services);
        var dialogs = fixture.Session.Dialogs;
        OverlayContext<int, bool>? active = null;
        var first = dialogs.ShowAsync<int, bool>(1, context =>
        {
            active = context;
            return new Border();
        });
        await fixture.LayoutAsync();
        var pending = dialogs.ShowAsync(AppShellOverlays.NumberPicker, 2);
        await fixture.LayoutAsync();

        active!.Complete(true);
        fixture.Window.Content = null;
        fixture.Window.Content = fixture.Host;
        await fixture.LayoutAsync();

        Assert.IsType<OverlayResult<bool>.Completed>(await first.WaitAsync(_timeout));
        Assert.False(probe.Opened.Reader.TryRead(out _));
        Assert.Equal(OverlayDismissal.HostClosed,
            Assert.IsType<OverlayResult<string>.Closed>(await pending.WaitAsync(_timeout)).Reason);
        Assert.False(fixture.Host.HasDialog);
    }

    [AvaloniaFact]
    public async Task ReattachWhileReplacingPopup_DoesNotMountDialogFromPreviousAttachment()
    {
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var fixture = new GeneratedOverlayFixture(services);
        var content = new TextBox();
        var popup = fixture.Session.Popups.ShowAsync<int, bool>(fixture.Anchor, 1, _ => content);
        await fixture.LayoutAsync();
        var window = fixture.Window;
        var host = fixture.Host;
        content.DetachedFromVisualTree += (_, _) =>
        {
            window.Content = null;
            window.Content = host;
        };

        var dialog = fixture.Session.Dialogs.ShowAsync<int, bool>(2, _ => new Border());
        await fixture.LayoutAsync();

        Assert.Equal(OverlayDismissal.Dismissed,
            Assert.IsType<OverlayResult<bool>.Closed>(await popup.WaitAsync(_timeout)).Reason);
        Assert.False(fixture.Host.HasDialog);
        Assert.Equal(OverlayDismissal.HostClosed,
            Assert.IsType<OverlayResult<bool>.Closed>(await dialog.WaitAsync(_timeout)).Reason);
    }

    [AvaloniaFact]
    public async Task ReattachDuringFactory_RejectsOldPresentationAndAdmitsNextRequest()
    {
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var fixture = new GeneratedOverlayFixture(services);
        var dialogs = fixture.Session.Dialogs;
        var window = fixture.Window;
        var host = fixture.Host;
        var stale = dialogs.ShowAsync<int, bool>(1, _ =>
        {
            window.Content = null;
            window.Content = host;
            return new Border();
        });
        await fixture.LayoutAsync();

        Assert.False(fixture.Host.HasDialog);
        Assert.Equal(OverlayDismissal.HostClosed,
            Assert.IsType<OverlayResult<bool>.Closed>(await stale.WaitAsync(_timeout)).Reason);
        var next = dialogs.ShowAsync<int, bool>(2, context =>
        {
            context.Complete(true);
            return new Border();
        });
        Assert.True(Assert.IsType<OverlayResult<bool>.Completed>(await next.WaitAsync(_timeout)).Value);
    }
}
