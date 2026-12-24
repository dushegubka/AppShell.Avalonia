namespace AppShell.Avalonia.SampleApp.ViewModels.Rename;

using System.Windows.Input;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class NameSuggestionViewModel
{
    private const string CopyFormat = "{0} (copy)";

    public NameSuggestionViewModel(OverlayContext<string, string> context)
    {
        Suggestion = string.Format(CopyFormat, context.Input.Trim());
        Accept = new EditorCommand(() => context.Complete(Suggestion));
        Cancel = new EditorCommand(context.Cancel);
    }

    public string Suggestion { get; }
    public ICommand Accept { get; }
    public ICommand Cancel { get; }
}
