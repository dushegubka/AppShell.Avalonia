namespace AppShell.Avalonia.Dispatch.ViewModels.Review;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Dispatch.Operations;

public sealed partial class ReviewViewModel : ObservableObject, IDisposable
{
    private readonly DispatchShift _shift;

    public ReviewViewModel(DispatchShift shift)
    {
        _shift = shift;
        shift.Changed += OnChange;
        Refresh();
    }

    public IReadOnlyList<RequestRow> Rows => _shift.Requests
        .Select(item => new RequestRow(item, ReferenceEquals(item, Comparison?.Ticket))).ToArray();

    public ComparisonViewModel? Comparison { get; private set; }
    public ComparisonViewModel? Focused { get; private set; }

    [RelayCommand]
    private void Select(Ticket ticket)
    {
        Comparison = new ComparisonViewModel(ticket);
        Focused = Comparison;
        OnPropertyChanged(nameof(Comparison));
        OnPropertyChanged(nameof(Rows));
        OnPropertyChanged(nameof(Focused));
    }

    private void OnChange(object? sender, EventArgs args) => Refresh();

    private void Refresh()
    {
        if (Comparison is not null && _shift.Requests.Any(item => ReferenceEquals(item, Comparison.Ticket)))
        {
            OnPropertyChanged(nameof(Rows));
            return;
        }

        Comparison = _shift.Requests.FirstOrDefault() is { } ticket ? new ComparisonViewModel(ticket) : null;
        Focused = null;
        OnPropertyChanged(nameof(Comparison));
        OnPropertyChanged(nameof(Rows));
        OnPropertyChanged(nameof(Focused));
    }

    public void Dispose() => _shift.Changed -= OnChange;
}
