namespace AppShell.Avalonia.SampleApp.ViewModels.Rename;

using System.Windows.Input;
using System.ComponentModel;
using global::AppShell.Avalonia.Overlays.Results;

public sealed class RenameViewModel : INotifyPropertyChanged
{
    private readonly OverlayContext<string, string> _context;

    public event PropertyChangedEventHandler? PropertyChanged;
    public bool CanSuggest => _context.Dismissal is not null;

    public RenameViewModel(OverlayContext<string, string> context)
    {
        _context = context;
        Name = context.Input;
        Save = new EditorCommand(() => context.Complete(Name));
        Cancel = new EditorCommand(context.Cancel);
    }

    public string Name
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
        }
    }

    public async Task SuggestAsync()
    {
        var result = await _context.ShowChildAsync<string, string>(Name,
            static child => new NameSuggestionViewModel(child));
        if (result is OverlayResult<string>.Completed accepted)
        {
            Name = accepted.Value;
        }
    }

    public ICommand Save { get; }
    public ICommand Cancel { get; }
}
