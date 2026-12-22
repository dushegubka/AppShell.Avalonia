namespace AppShell.Avalonia.Dispatch.ViewModels.Forms;

using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class ConfirmViewModel
{
    private readonly OverlayContext<string, bool> _context;

    public ConfirmViewModel(OverlayContext<string, bool> context)
    {
        _context = context;
    }

    public string Message => _context.Input;

    [RelayCommand]
    private void Accept() => _context.Complete(true);

    [RelayCommand]
    private void Cancel() => _context.Cancel();
}
