namespace AppShell.Avalonia.Dispatch.ViewModels.Trains;

using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;

public sealed partial class ItineraryViewModel : ObservableObject, IDisposable
{
    private readonly INavigator _navigator;
    private readonly DispatchShift _shift;
    private readonly int _number;

    public ItineraryViewModel(PageContext<int> context, DispatchShift shift, INavigator navigator)
    {
        _number = context.Input;
        _navigator = navigator;
        _shift = shift;
        shift.Changed += OnChange;
        shift.PropertyChanged += OnTime;
    }

    public TrainRun Run => _shift.Find(_number);

    public IReadOnlyList<StopViewModel> Stops
    {
        get
        {
            var next = Run.Stops.TakeWhile(stop => stop.Minute <= _shift.Now).Count();
            return Run.Stops.Select((stop, index) => new StopViewModel(stop, index, next)).ToArray();
        }
    }

    [RelayCommand]
    private Task BackAsync(CancellationToken token) => _navigator.GoBackAsync(token);

    private void OnTime(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DispatchShift.Now))
        {
            OnPropertyChanged(nameof(Stops));
        }
    }

    private void OnChange(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(Run));
        OnPropertyChanged(nameof(Stops));
    }

    public void Dispose()
    {
        _shift.Changed -= OnChange;
        _shift.PropertyChanged -= OnTime;
    }
}
