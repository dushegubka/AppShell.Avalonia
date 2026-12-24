namespace AppShell.Avalonia.SampleApp.ViewModels.Documents;

using global::AppShell.Avalonia.Navigation.State;

public sealed class DocumentEditorViewModel : IRestorable<string>
{
    private const string InitialText = "Project notes";

    public string Text { get; set; } = InitialText;
    public string Capture() => Text;
    public void Restore(string state) => Text = state;

    internal bool IsDirty => !string.Equals(Text, InitialText, StringComparison.Ordinal);
}
