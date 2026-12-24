namespace AppShell.Avalonia.SampleApp.ViewModels.Meetings;

using System.Collections.ObjectModel;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.SampleApp.Services.Meetings;

public sealed class MeetingViewModel
{
    private readonly OverlayContext<MeetingDraft, MeetingDraft> _context;
    private readonly IMeetingParticipantPicker _participantPicker;

    public MeetingViewModel(OverlayContext<MeetingDraft, MeetingDraft> context, IMeetingParticipantPicker participantPicker)
    {
        _context = context;
        _participantPicker = participantPicker;
        Title = context.Input.Title;
        StartsAt = context.Input.StartsAt;
        Participants = new ObservableCollection<Participant>(context.Input.Participants);
    }

    public string Title { get; set; }
    public string StartsAt { get; set; }
    public ObservableCollection<Participant> Participants { get; }

    internal async Task PickParticipantsAsync()
    {
        if (await _participantPicker.PickAsync(Participants.ToArray()) is { } selected)
        {
            Participants.Clear();
            foreach (var participant in selected)
            {
                Participants.Add(participant);
            }
        }
    }

    public void Save() => _context.Complete(new MeetingDraft(Title, StartsAt, Participants.ToArray()));
    public void Cancel() => _context.Cancel();
}
