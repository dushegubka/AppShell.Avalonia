namespace AppShell.Avalonia.Meridian.ViewModels.Inspector;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Meridian.ViewModels.Flights;

public sealed class SummaryViewModel
{
    private readonly INavigator _navigation;

    public SummaryViewModel(PageContext<FocusViewModel> context, INavigator navigation)
    {
        _navigation = navigation;
        Focus = context.Input;
    }

    public FocusViewModel Focus { get; }
    public Task Crew() => _navigation.PushAsync(AppShellPages.Crew, Focus);
    public Task Baggage() => _navigation.PushAsync(AppShellPages.Baggage, Focus);
    public Task Services() => _navigation.PushAsync(AppShellPages.Services, Focus);
}
