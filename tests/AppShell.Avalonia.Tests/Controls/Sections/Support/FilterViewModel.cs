namespace AppShell.Avalonia.Tests.Controls.Sections.Support;

using global::AppShell.Avalonia.Navigation.State;

internal sealed class FilterViewModel : IRestorable<string>
{
    public string Filter { get; set; } = "";
    public string Capture() => Filter;
    public void Restore(string state) => Filter = state;
}
