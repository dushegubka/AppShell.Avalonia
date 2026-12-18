namespace AppShell.Avalonia.Overlays.Hosting;

using global::AppShell.Avalonia.Overlays.Results;

internal interface IOverlayCompletion
{
    void Close(OverlayDismissal reason);
    void Fail(Exception exception);
}
