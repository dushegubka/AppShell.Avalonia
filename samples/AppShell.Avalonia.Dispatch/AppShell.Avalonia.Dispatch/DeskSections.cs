namespace AppShell.Avalonia.Dispatch;

using global::AppShell.Avalonia.Overlays.Popups;

public static class DeskSections
{
    public const string Board = "board";
    public const string Trains = "trains";
    public const string Requests = "requests";
    public const string Teams = "teams";
    public const string Journal = "journal";
    public static PopupAnchorId FilterAnchor { get; } = new("schedule-filter");
}
