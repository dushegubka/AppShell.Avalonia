namespace AppShell.Avalonia.SampleApp.ViewModels.Mail;

using System.ComponentModel;
using global::AppShell.Avalonia.Navigation.Regions;

public sealed class InboxViewModel : INotifyPropertyChanged
{
    private static readonly MailMessage _itinerary = new("Ava", "Weekend trip",
        "I booked the morning train. The return ticket is in the itinerary.",
        "Itinerary", "Central Station → Riverside", "Saturday · 09:20 – 10:45");

    private static readonly MailMessage _meeting = new("Noah", "Design review",
        "Here is the agenda for our next review. We’ll start with the navigation prototype.",
        "Agenda", "1. Inbox and attachments", "2. Keyboard navigation and Back");

    private CancellationTokenSource? _pendingOpen;

    public InboxViewModel()
    {
        Reader.Changed += (_, _) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanGoForward)));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public NavigationRegion Reader { get; } = new() { ForwardLimit = 8, RestorationKey = "reader" };
    public bool CanGoForward => Reader.CanGoForward;
    public Task GoForward() => Reader.GoForwardAsync();

    public MailMessage First => _itinerary;
    public MailMessage Second => _meeting;

    public Task OpenFirst() => OpenAsync(First);
    public Task OpenSecond() => OpenAsync(Second);

    private async Task OpenAsync(MailMessage message)
    {
        using var opening = new CancellationTokenSource();
        var previous = _pendingOpen;
        _pendingOpen = opening;
        try
        {
            previous?.Cancel();
            await Reader.ReplaceStackAsync(AppShellPages.Message, message, opening.Token);
        }
        catch (OperationCanceledException) when (opening.IsCancellationRequested)
        {
            // A newer selection superseded this request while the reader was busy or detached.
        }
        finally
        {
            if (ReferenceEquals(_pendingOpen, opening))
            {
                _pendingOpen = null;
            }
        }
    }
}
