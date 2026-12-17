namespace AppShell.Avalonia.Clinic.ViewModels.Work;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;

public sealed record WorkRow
{
    public WorkRow(string title, string description, string badge, Intent intent = Intent.Info)
    {
        Title = title;
        Description = description;
        Badge = badge;
        Intent = intent;
    }

    public string Title { get; }
    public string Description { get; }
    public string Badge { get; }
    public Intent Intent { get; }
    public Step Step { get; init; }
    public int Id { get; init; }
    public Role Role { get; init; }
    public Module Destination { get; init; }
    public Entry? Document { get; init; }
    public bool Clickable => Intent != Intent.Info;
    public bool Highlight => Intent is Intent.Action or Intent.Role or Intent.Patient or Intent.NewPerson;

    public string Initials => string.Concat(Title.Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Take(2).Select(word => word[0])).ToUpperInvariant();
}
