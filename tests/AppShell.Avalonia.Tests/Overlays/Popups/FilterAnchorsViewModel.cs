namespace AppShell.Avalonia.Tests.Overlays.Popups;

using global::AppShell.Avalonia.Overlays.Popups;

public sealed class FilterAnchorsViewModel
{
    public static PopupAnchorId Search { get; } = new("search");

    public PopupAnchorId? Current { get; init; }
}
