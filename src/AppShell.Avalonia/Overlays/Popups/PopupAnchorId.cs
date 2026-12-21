namespace AppShell.Avalonia.Overlays.Popups;

using System.Text.Json.Serialization;

/// <summary>Case-sensitive identifier of a popup anchor in one overlay host.</summary>
public readonly record struct PopupAnchorId
{
    private readonly string _value;

    [JsonConstructor]
    public PopupAnchorId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        _value = value;
    }

    public string Value
    {
        get => _value;
        init
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            _value = value;
        }
    }

    /// <summary>Converts a literal from compiled XAML to the same identifier used by IPopupService.</summary>
    public static PopupAnchorId Parse(string value) => new(value);

    public void Deconstruct(out string value)
    {
        value = Value;
    }
}
