namespace AppShell.Avalonia.Atlas.ViewModels.Radio;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Atlas.Fieldwork;

public sealed class ObservationViewModel
{
    private readonly INavigator _navigation;

    public ObservationViewModel(PageContext<Signal> context, INavigator navigation)
    {
        Signal = context.Input;
        _navigation = navigation;
    }

    public Signal Signal { get; }
    public Task Back() => _navigation.GoBackAsync();
}
