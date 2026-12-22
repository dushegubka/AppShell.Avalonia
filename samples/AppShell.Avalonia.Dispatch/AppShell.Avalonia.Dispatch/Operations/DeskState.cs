namespace AppShell.Avalonia.Dispatch.Operations;

using global::AppShell.Avalonia.Dispatch.ViewModels.Desk;
using global::AppShell.Avalonia.Navigation.State;

public sealed record DeskState
{
    public required NavigationState<int> Navigation { get; init; }
    public bool Expanded { get; init; }
    public int? TicketNumber { get; init; }
    public required int Number { get; init; }
    public required RunFilter Filter { get; init; }
    public required int WindowStart { get; init; }
    public required int VisibleMinutes { get; init; }
    public required bool SortByDelay { get; init; }
}
