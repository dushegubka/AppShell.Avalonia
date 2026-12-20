namespace AppShell.Avalonia.Inventory.ViewModels;

using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class SettingsViewModel
{
    private readonly OverlayContext<string, SettingsAction> _context;

    public SettingsViewModel(OverlayContext<string, SettingsAction> context) => _context = context;

    public string StoragePath => _context.Input;

    [RelayCommand]
    private void Choose(SettingsAction action) => _context.Complete(action);

    [RelayCommand]
    private void Cancel() => _context.Cancel();
}
