namespace AppShell.Avalonia.Meridian.ViewModels.Inspector;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Meridian.ViewModels.Flights;

public abstract class InspectorViewModel
{
    private readonly INavigator _navigator;

    protected InspectorViewModel(FocusViewModel focus, INavigator navigator)
    {
        Focus = focus;
        _navigator = navigator;
    }

    public FocusViewModel Focus { get; }
    public Task Back() => _navigator.GoBackAsync();
}
