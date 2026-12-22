namespace AppShell.Avalonia.Dispatch.ViewModels.Forms;

using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class CrewPickerViewModel
{
    private readonly OverlayContext<int, Crew> _context;

    public CrewPickerViewModel(OverlayContext<int, Crew> context, DispatchShift shift)
    {
        _context = context;
        Crews = shift.Crews;
        Current = Crews.First(crew => crew.Id == context.Input);
    }

    public IReadOnlyList<Crew> Crews { get; }
    public Crew Current { get; }

    [RelayCommand]
    private void Choose(Crew crew) => _context.Complete(crew);

    [RelayCommand]
    private void Close() => _context.Cancel();
}
