namespace AppShell.Avalonia.Dispatch.ViewModels.Trains;

using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed partial class CheckpointViewModel
{
    private readonly PageContext<int, int> _context;

    public CheckpointViewModel(PageContext<int, int> context, DispatchShift shift)
    {
        _context = context;
        Run = shift.Find(context.Input);
    }

    public TrainRun Run { get; }

    [RelayCommand]
    private Task PickAsync(Stop stop)
    {
        var index = Run.Stops.TakeWhile(candidate => candidate != stop).Count();
        return index == Run.Stops.Count ? Task.CompletedTask : _context.CompleteAsync(index);
    }

    [RelayCommand]
    private Task CancelAsync() => _context.CancelAsync();
}
