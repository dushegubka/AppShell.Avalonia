namespace AppShell.Avalonia.SampleApp.ViewModels.Meetings;

public sealed class ParticipantChoice
{
    public ParticipantChoice(Participant participant, bool isSelected)
    {
        Participant = participant;
        IsSelected = isSelected;
    }

    public Participant Participant { get; }
    public bool IsSelected { get; set; }
}
