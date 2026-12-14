namespace AppShell.Avalonia.SampleApp.ViewModels.Mail;

using global::AppShell.Avalonia.Navigation.Regions;
using Microsoft.Extensions.DependencyInjection;

public sealed class InboxViewModel
{
    private static readonly MailMessage _itinerary = new("Ava", "Weekend trip",
        "I booked the morning train. The return ticket is in the itinerary.",
        "Itinerary", "Central Station → Riverside", "Saturday · 09:20 – 10:45");

    private static readonly MailMessage _meeting = new("Noah", "Design review",
        "Here is the agenda for our next review. We’ll start with the navigation prototype.",
        "Agenda", "1. Inbox and attachments", "2. Keyboard navigation and Back");

    public NavigationRegion Reader { get; } = new();

    public MailMessage First => _itinerary;
    public MailMessage Second => _meeting;

    public Task OpenFirst() => Reader.ReplaceStackAsync(AppShellPages.Message, First);
    public Task OpenSecond() => Reader.ReplaceStackAsync(AppShellPages.Message, Second);
}
