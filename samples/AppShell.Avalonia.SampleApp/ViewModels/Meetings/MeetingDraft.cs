namespace AppShell.Avalonia.SampleApp.ViewModels.Meetings;

public sealed record MeetingDraft(string Title, string StartsAt, Participant[] Participants);
