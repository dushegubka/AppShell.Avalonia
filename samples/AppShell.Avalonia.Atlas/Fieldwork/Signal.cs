namespace AppShell.Avalonia.Atlas.Fieldwork;

public sealed record Signal(
    int Id,
    int MissionId,
    CrewMember Sender,
    string Time,
    string Subject,
    string Body,
    string Observation,
    bool IsUnread = true);
