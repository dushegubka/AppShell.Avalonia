namespace AppShell.Avalonia.SampleApp.Examples.StateLabs;

using global::AppShell.Avalonia.Overlays.Results;

internal sealed class LabPeopleModel
{
    private readonly OverlayContext<int, string> _context;

    public LabPeopleModel(StaffDirectory directory, OverlayContext<int, string> context)
    {
        _context = context;
        Directory = directory;
    }

    internal StaffDirectory Directory { get; }
    internal string[] Members => Directory.Members(_context.Input);
    internal void Select(string name) => _context.Complete($"{name} · StaffDirectory #{Directory.Id}");
    internal void Cancel() => _context.Cancel();
}
