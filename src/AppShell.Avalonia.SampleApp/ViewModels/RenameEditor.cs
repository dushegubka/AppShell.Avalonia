namespace AppShell.Avalonia.SampleApp.ViewModels;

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

    private sealed class EditorCommand : ICommand
    {
        private readonly Action _execute;

        public EditorCommand(Action execute)
        {
            _execute = execute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _execute();
    }
}
