namespace AppShell.Avalonia.Tests.Overlays.Toasts;

using AwesomeAssertions;
using global::Avalonia;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;

public sealed class ToastServiceContractTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task MinimalService_TextFormsRouteThroughOneOperation()
    {
        // Arrange
        var recording = new RecordingToastService();
        IToastService toasts = recording;
        var point = new Point(10, 20);
        var key = new ToastKey("save");
        var duration = TimeSpan.FromSeconds(4);
        using var source = new CancellationTokenSource();

        // Act
        var shown = await toasts.ShowAtAsync(point, key, "saving", duration, source.Token)
            .WaitAsync(_timeout, TestContext.Current.CancellationToken);

        // Assert
        shown.Should().Be(OverlayDismissal.Dismissed);
        recording.LastText.Should().Be(("saving", key, point, duration, source.Token));

        toasts.Notify("saved", source.Token);

        recording.LastText.Should().Be(("saved", null, null, null, source.Token));
    }

    [Fact]
    public async Task TextShortcuts_ForwardNamedAndPositionalTokens()
    {
        // Arrange
        var recording = new RecordingToastService();
        IToastService toasts = recording;
        var point = new Point(10, 20);
        using var source = new CancellationTokenSource();

        // Act & Assert
        await toasts.ShowAsync("named", cancellationToken: source.Token)
            .WaitAsync(_timeout, TestContext.Current.CancellationToken);
        recording.LastText.Token.Should().Be(source.Token);
        await toasts.ShowAsync("positional", source.Token).WaitAsync(_timeout, TestContext.Current.CancellationToken);
        recording.LastText.Token.Should().Be(source.Token);
        await toasts.ShowAtAsync(point, "positioned", source.Token)
            .WaitAsync(_timeout, TestContext.Current.CancellationToken);
        recording.LastText.Position.Should().Be(point);
        recording.LastText.Token.Should().Be(source.Token);
    }
}
