namespace AppShell.Avalonia.SampleApp.ViewModels.Meetings;

using System.Collections.ObjectModel;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.SampleApp.Services.Meetings;

public sealed class ParticipantPickerViewModel
{
    private readonly OverlayContext<Participant[], Participant[]> _context;
    private readonly IParticipantDirectory _directory;
    private Task? _loading;

    public ParticipantPickerViewModel(OverlayContext<Participant[], Participant[]> context, IParticipantDirectory directory)
    {
        _context = context;
        _directory = directory;
    }

    public ObservableCollection<ParticipantChoiceViewModel> Choices { get; } = [];

    internal Task LoadAsync() => _loading ??= LoadChoicesAsync();

    private async Task LoadChoicesAsync()
    {
        var participants = await _directory.ListAsync();
        var selectedIds = _context.Input.Select(static participant => participant.Id).ToHashSet();
        foreach (var participant in participants)
        {
            Choices.Add(new ParticipantChoiceViewModel(participant, selectedIds.Contains(participant.Id)));
        }
    }

    internal void Apply() => _context.Complete(Choices.Where(static choice => choice.IsSelected)
        .Select(static choice => choice.Participant).ToArray());

    internal void Cancel() => _context.Cancel();
}
