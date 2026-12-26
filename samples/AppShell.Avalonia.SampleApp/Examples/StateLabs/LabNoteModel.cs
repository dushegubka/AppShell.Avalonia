namespace AppShell.Avalonia.SampleApp.Examples.StateLabs;

using global::AppShell.Avalonia.Navigation.State;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class LabNoteModel : IRestorable<string>
{
    internal string Draft { get; set; } = Pick("Сверить накладную", "Check the invoice");

    internal event Action<string>? Restored;

    public string Capture() => Draft;

    public void Restore(string state)
    {
        Draft = state;
        Restored?.Invoke(state);
    }
}
