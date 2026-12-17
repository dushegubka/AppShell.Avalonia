namespace AppShell.Avalonia.Overlays.Popups;

/// <summary>Case-sensitive identifier of a popup anchor in one overlay host.</summary>
public readonly record struct PopupAnchorId(string Value)
{
    /// <summary>Converts a literal from compiled XAML to the same identifier used by IPopupService.</summary>
    public static PopupAnchorId Parse(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return new PopupAnchorId(value);
    }
}
