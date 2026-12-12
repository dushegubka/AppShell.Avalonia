namespace AppShell.Avalonia.SampleApp.ViewModels;

using global::AppShell.Avalonia.SampleApp.ViewModels.Rename;
using System.Windows.Input;
using global::AppShell.Avalonia.Overlays;

public sealed class RenameEditor
{
    public RenameEditor(OverlayContext<string, string> context)
    {
        Name = context.Input;
        Save = new EditorCommand(() => context.Complete(Name));
        Cancel = new EditorCommand(context.Cancel);
    }

    public string Name { get; set; }
    public ICommand Save { get; }
    public ICommand Cancel { get; }
}
