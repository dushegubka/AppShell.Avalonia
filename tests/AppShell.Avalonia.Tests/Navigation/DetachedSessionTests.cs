namespace AppShell.Avalonia.Tests.Navigation;

using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class DetachedSessionTests
{
    [AvaloniaFact]
    public async Task PushAsync_WithoutHost_ReturnsHostUnavailableWithoutInvokingFactory()
    {
        await using var session = new AppShellSession();
        var requests = 0;
        var request = new ShellPageRequest(_ =>
        {
            requests++;
            return ValueTask.FromResult(new ShellPageContent(new object()));
        });

        var result = await session.Navigation.PushAsync(request);

        Assert.Equal(NavigationResult.HostUnavailable, result);
        Assert.Equal(0, requests);
    }

    [AvaloniaFact]
    public async Task ShowAsync_WithoutHost_ReturnsHostClosedWithoutInvokingFactory()
    {
        await using var session = new AppShellSession();
        var requests = 0;

        var result = await session.Dialogs.ShowAsync<string, string>("draft", context =>
        {
            requests++;
            return context.Input;
        });

        Assert.Equal(OverlayDismissal.HostClosed, Assert.IsType<OverlayResult<string>.Closed>(result).Reason);
        Assert.Equal(0, requests);
    }
}
