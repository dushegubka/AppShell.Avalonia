namespace AppShell.Avalonia.SampleApp.ViewModels.Rename;

using global::AppShell.Avalonia.Overlays.Results;

public sealed class DiscardRenamePrompt
{
    private readonly OverlayContext<string, bool> _context;

    public DiscardRenamePrompt(OverlayContext<string, bool> context)
    {
        _context = context;
    }

    public string Message => _context.Input;

    public void KeepEditing() => _context.Complete(false);

    public void Discard() => _context.Complete(true);
}
