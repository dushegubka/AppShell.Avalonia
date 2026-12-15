namespace AppShell.Avalonia.Meridian.ViewModels.Inspector;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Meridian.ViewModels.Flights;

public sealed class BaggageViewModel : InspectorViewModel
{
    public BaggageViewModel(PageContext<FocusViewModel> context, INavigator navigator)
        : base(context.Input, navigator)
    {
    }

    public int Bags => Focus.Current.Passengers * 8 / 10;
    public int Weight => Bags * 17;
    public int Loaded => 60 + Focus.Current.Id % 41;
}
