namespace AppShell.Avalonia.Patchbay.ViewModels.Forms;

using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Patchbay.ViewModels.Planning;

public sealed partial class ReviewViewModel
{
    private readonly OverlayContext<BoardViewModel, int> _context;
    private readonly int _version;

    public ReviewViewModel(OverlayContext<BoardViewModel, int> context)
    {
        _context = context;
        _version = context.Input.Version;
        Changes = context.Input.Steps.Select(PlanText.Describe).ToArray();
    }

    public IReadOnlyList<string> Changes { get; }

    [RelayCommand]
    private void Accept() => _context.Complete(_version);

    [RelayCommand]
    private void Cancel() => _context.Cancel();
}
