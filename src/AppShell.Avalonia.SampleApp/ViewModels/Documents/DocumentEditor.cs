namespace AppShell.Avalonia.SampleApp.ViewModels.Documents;

public sealed class DocumentEditor
{
    private const string InitialText = "Project notes";

    public string Text { get; set; } = InitialText;
    internal bool IsDirty => !string.Equals(Text, InitialText, StringComparison.Ordinal);
}
