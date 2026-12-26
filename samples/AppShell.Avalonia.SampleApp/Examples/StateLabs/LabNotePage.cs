namespace AppShell.Avalonia.SampleApp.Examples.StateLabs;

using global::Avalonia.Controls;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::AppShell.Avalonia.Navigation.Registration;

[AppShellPage<LabNoteModel>(Name = "LabNote", RestoreKey = "lab.note", RestoreVersion = 2)]
internal sealed class LabNotePage : ContentPage
{
    public LabNotePage(LabNoteModel note)
    {
        DataContext = note;
        Header = Pick("Черновик", "Draft");
        var editor = new TextBox { Text = note.Draft, AcceptsReturn = true, MinHeight = 68 };
        editor.TextChanged += (_, _) => note.Draft = editor.Text ?? string.Empty;
        Loaded += (_, _) => editor.Text = note.Draft;
        Content = LabUi.Panel(LabUi.Label(Pick("Текст заметки", "Note text")), editor);
    }
}
