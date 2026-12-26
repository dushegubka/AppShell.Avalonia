namespace AppShell.Avalonia.SampleApp.Examples.Expert.DetachDocument;

using global::Avalonia.Controls;

internal sealed class DraftCopy
{
    internal DraftCopy(TextBox editor)
    {
        Text = editor.Text ?? string.Empty;
        SelectionStart = editor.SelectionStart;
        SelectionEnd = editor.SelectionEnd;
    }

    internal string Text { get; }
    private int SelectionStart { get; }
    private int SelectionEnd { get; }

    internal void ApplyTo(TextBox editor)
    {
        editor.Text = Text;
        editor.SelectionStart = SelectionStart;
        editor.SelectionEnd = SelectionEnd;
    }
}
