namespace AppShell.Avalonia.SampleApp.Services.Meetings;

using global::AppShell.Avalonia.SampleApp.ViewModels.Meetings;

public interface IParticipantDirectory
{
    Task<IReadOnlyList<Participant>> ListAsync();
}
