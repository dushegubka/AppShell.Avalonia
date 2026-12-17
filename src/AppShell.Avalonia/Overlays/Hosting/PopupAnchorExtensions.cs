namespace AppShell.Avalonia.Overlays.Hosting;

using System.ComponentModel;
using global::AppShell.Avalonia.Overlays.Popups;

/// <summary>Allow existing comparisons of GetPopupAnchor with its former string value.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class PopupAnchorExtensions
{
    extension(PopupAnchorId?)
    {
        public static bool operator ==(PopupAnchorId? anchor, string? value) => anchor?.Value == value;
        public static bool operator !=(PopupAnchorId? anchor, string? value) => anchor?.Value != value;
        public static bool operator ==(string? value, PopupAnchorId? anchor) => anchor == value;
        public static bool operator !=(string? value, PopupAnchorId? anchor) => anchor != value;
    }
}
