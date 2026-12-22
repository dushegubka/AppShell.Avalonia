namespace AppShell.Avalonia.Dispatch.ViewModels.Forms;

using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Dispatch.ViewModels.Desk;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class FilterViewModel
{
    private readonly OverlayContext<RunFilter, RunFilter> _context;

    public FilterViewModel(OverlayContext<RunFilter, RunFilter> context)
    {
        _context = context;
    }

    public RunFilter Current => _context.Input;

    [RelayCommand]
    private void Apply(RunFilter filter) => _context.Complete(filter);

    [RelayCommand]
    private void Close() => _context.Cancel();
}
