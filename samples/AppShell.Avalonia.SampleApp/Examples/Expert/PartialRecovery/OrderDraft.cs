namespace AppShell.Avalonia.SampleApp.Examples.Expert.PartialRecovery;

using global::AppShell.Avalonia.Navigation.State;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class OrderDraft : IRestorable<string>
{
    internal string Note { get; set; } = Pick("Уточнить срок поставки", "Confirm the delivery date");

    internal event Action<string>? Restored;

    public string Capture() => Note;

    public void Restore(string state)
    {
        Note = state;
        Restored?.Invoke(state);
    }
}
