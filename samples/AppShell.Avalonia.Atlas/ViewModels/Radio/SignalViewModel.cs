namespace AppShell.Avalonia.Atlas.ViewModels.Radio;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Atlas.Fieldwork;

public sealed class SignalViewModel
{
    private readonly INavigator _navigation;

    public SignalViewModel(PageContext<Signal> context, INavigator navigation)
    {
        Signal = context.Input;
        _navigation = navigation;
    }

    public Signal Signal { get; }
    public Task Back() => _navigation.GoBackAsync();
    public Task OpenObservation() => _navigation.PushAsync(AppShellPages.Observation, Signal);

    public Task OpenMission()
    {
        var root = _navigation.Root;
        var link = root.Links.CreateUri(AppShellPages.Mission, Signal.MissionId);
        return root.OpenAsync(link);
    }
}
