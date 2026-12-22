namespace AppShell.Avalonia.Dispatch.ViewModels.Review;

using global::AppShell.Avalonia.Dispatch.Operations;

public sealed class RequestRow
{
    internal RequestRow(Ticket ticket, bool selected)
    {
        Ticket = ticket;
        IsSelected = selected;
    }

    public Ticket Ticket { get; }
    public bool IsSelected { get; }
}
