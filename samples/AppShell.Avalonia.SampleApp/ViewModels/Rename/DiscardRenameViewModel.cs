namespace AppShell.Avalonia.SampleApp.ViewModels.Rename;

using global::AppShell.Avalonia.Overlays.Results;

public sealed class DiscardRenameViewModel
{
    private readonly OverlayContext<string, bool> _context;

    public DiscardRenameViewModel(OverlayContext<string, bool> context)
    {
        _context = context;
    }

    public string Message => _context.Input;

    public void KeepEditing() => _context.Complete(false);

    public void Discard() => _context.Complete(true);
}
