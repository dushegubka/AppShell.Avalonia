namespace AppShell.Avalonia.Dispatch.ViewModels.Forms;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class NoteViewModel : ObservableObject
{
    private readonly OverlayContext<TrainRun, string> _context;

    public NoteViewModel(OverlayContext<TrainRun, string> context)
    {
        _context = context;
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    public partial string Text { get; set; } = string.Empty;

    public TrainRun Run => _context.Input;
    private bool CanSend => !string.IsNullOrWhiteSpace(Text);

    [RelayCommand(CanExecute = nameof(CanSend))]
    private void Send() => _context.Complete(Text.Trim());
}
