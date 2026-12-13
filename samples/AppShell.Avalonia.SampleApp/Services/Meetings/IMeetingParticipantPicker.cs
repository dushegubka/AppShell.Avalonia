namespace AppShell.Avalonia.SampleApp.Services.Meetings;

using global::AppShell.Avalonia.SampleApp.ViewModels.Meetings;

public interface IMeetingParticipantPicker
{
    Task<Participant[]?> PickAsync(Participant[] currentParticipants);
}
