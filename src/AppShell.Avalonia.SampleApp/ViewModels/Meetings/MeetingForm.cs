namespace AppShell.Avalonia.SampleApp.ViewModels.Meetings;

using System.Collections.ObjectModel;
using global::AppShell.Avalonia.Overlays;
using Microsoft.Extensions.DependencyInjection;

public sealed class MeetingForm
{
    private readonly OverlayContext<MeetingDraft, MeetingDraft> _context;

    public MeetingForm(OverlayContext<MeetingDraft, MeetingDraft> context)
    {
        _context = context;
        Title = context.Input.Title;
        StartsAt = context.Input.StartsAt;
        Participants = new ObservableCollection<Participant>(context.Input.Participants);
    }

    public string Title { get; set; }
    public string StartsAt { get; set; }
    public ObservableCollection<Participant> Participants { get; }
    public bool KeepMeetingVisible { get; set; }

    internal async Task PickParticipantsAsync()
    {
        var visibility = KeepMeetingVisible ? ParentModalVisibility.KeepVisible : ParentModalVisibility.Hide;
        var result = await _context.ShowChildAsync(
            AppShellOverlays.ParticipantPicker, Participants.ToArray(), ModalPresentation.Dialog, visibility);

        if (result is OverlayResult<Participant[]>.Completed selected)
        {
            Participants.Clear();
            foreach (var participant in selected.Value)
            {
                Participants.Add(participant);
            }
        }
    }

    internal void Save() => _context.Complete(new MeetingDraft(Title, StartsAt, Participants.ToArray()));
    internal void Cancel() => _context.Cancel();
}
