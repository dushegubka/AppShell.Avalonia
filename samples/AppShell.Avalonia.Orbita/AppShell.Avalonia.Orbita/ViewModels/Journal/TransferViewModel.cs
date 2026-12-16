namespace AppShell.Avalonia.Orbita.ViewModels.Journal;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class TransferViewModel : ObservableObject
{
    private readonly OverlayContext<EntryViewModel, bool> _context;

    public TransferViewModel(OverlayContext<EntryViewModel, bool> context)
    {
        _context = context;
    }

    [RelayCommand]
    private void Undo() => _context.Complete(true);
}
