namespace AppShell.Avalonia.Meridian.ViewModels.Inspector;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Meridian.ViewModels.Flights;

public sealed class ServicesViewModel : InspectorViewModel
{
    public ServicesViewModel(PageContext<FocusViewModel> context, INavigator navigator)
        : base(context.Input, navigator)
    {
    }
}
