namespace AppShell.Avalonia.Tests.Overlays.Registration.Support;

using System.Threading.Channels;

internal sealed class OverlayProbe
{
    public Channel<NumberPickerModel> Opened { get; } = Channel.CreateUnbounded<NumberPickerModel>();
}
