namespace AppShell.Avalonia.SampleApp.Examples.LinkLabs;

using global::AppShell.Avalonia.Overlays.Results;

internal sealed class LabAddressViewModel
{
    private readonly OverlayContext<string, string> _context;

    public LabAddressViewModel(OverlayContext<string, string> context)
    {
        _context = context;
    }

    internal string Address => _context.Input;
    internal void Confirm(string address) => _context.Complete(address);
    internal void Cancel() => _context.Cancel();
}
