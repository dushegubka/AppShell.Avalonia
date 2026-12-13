namespace AppShell.Avalonia.SampleApp.Services.Meetings;

using global::AppShell.Avalonia.SampleApp.ViewModels.Meetings;

internal sealed class SampleParticipantDirectory : IParticipantDirectory
{
    public Task<IReadOnlyList<Participant>> ListAsync() =>
        Task.FromResult<IReadOnlyList<Participant>>(
        [
            new(1, "Anna Smirnova"),
            new(2, "Ivan Petrov"),
            new(3, "Maria Volkova")
        ]);
}
