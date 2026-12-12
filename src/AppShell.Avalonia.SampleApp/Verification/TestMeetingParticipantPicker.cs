namespace AppShell.Avalonia.SampleApp.Verification;

using global::AppShell.Avalonia.SampleApp.Services.Meetings;
using global::AppShell.Avalonia.SampleApp.ViewModels.Meetings;

internal sealed class TestMeetingParticipantPicker : IMeetingParticipantPicker
{
    private readonly Participant _participant;

    public TestMeetingParticipantPicker(Participant participant)
    {
        _participant = participant;
    }

    public Participant[]? Input { get; private set; }

    public Task<Participant[]?> PickAsync(Participant[] currentParticipants)
    {
        Input = currentParticipants;
        return Task.FromResult<Participant[]?>([_participant]);
    }
}
