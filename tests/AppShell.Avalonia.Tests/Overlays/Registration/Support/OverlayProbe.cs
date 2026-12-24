namespace AppShell.Avalonia.Tests.Overlays.Registration.Support;

using System.Threading.Channels;

internal sealed class OverlayProbe
{
    public Channel<NumberPickerViewModel> Opened { get; } = Channel.CreateUnbounded<NumberPickerViewModel>();
}
