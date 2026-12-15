namespace AppShell.Avalonia.Atlas.ViewModels.Missions;

using global::AppShell.Avalonia.Overlays.Dismissal;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Atlas.Fieldwork;

public sealed class PlanViewModel : Bindable
{
    private const string DiscardPrompt = "Закрыть форму и потерять изменения?";
    private readonly OverlayContext<MissionPlan, MissionPlan> _context;
    private string? _title;
    private CrewMember _owner;

    public PlanViewModel(OverlayContext<MissionPlan, MissionPlan> context, Expedition expedition)
    {
        _context = context;
        _owner = context.Input.Owner;
        _title = context.Input.Title;
        Site = context.Input.Site;
        Expedition = expedition;
        context.CanDismissAsync = CanDismissAsync;
    }

    public Expedition Expedition { get; }

    public string? Title
    {
        get => _title;
        set
        {
            if (Set(ref _title, value))
            {
                Notify(nameof(IsValid));
            }
        }
    }

    public bool IsValid => !string.IsNullOrWhiteSpace(Title);
    public Site? Site { get; set; }
    public CrewMember Owner => _owner;

    public async Task ChooseOwner()
    {
        var result = await _context.ShowChildAsync(AppShellOverlays.CrewPicker, Owner, ModalPresentation.Dialog);
        if (result is OverlayResult<CrewMember>.Completed selected)
        {
            Set(ref _owner, selected.Value, nameof(Owner));
        }
    }

    public void Save()
    {
        if (!string.IsNullOrWhiteSpace(Title) && Site is not null)
        {
            _context.Complete(new MissionPlan(Title.Trim(), Site, Owner));
        }
    }

    public void Cancel() => _context.Cancel();

    private ValueTask<bool> CanDismissAsync(OverlayDismissRequest request) =>
        IsValid || Site != _context.Input.Site || Owner != _context.Input.Owner
            ? new ValueTask<bool>(request.ConfirmAsync(DiscardPrompt))
            : ValueTask.FromResult(true);
}
