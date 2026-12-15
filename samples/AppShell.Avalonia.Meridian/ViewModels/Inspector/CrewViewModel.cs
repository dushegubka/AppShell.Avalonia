namespace AppShell.Avalonia.Meridian.ViewModels.Inspector;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Meridian.ViewModels.Flights;

public sealed class CrewViewModel : InspectorViewModel
{
    public CrewViewModel(PageContext<FocusViewModel> context, INavigator navigator)
        : base(context.Input, navigator)
    {
    }

    private static readonly string[] _captains = ["Антон Карпов", "Олег Ли", "Тимур Беляев"];
    private static readonly string[] _officers = ["Мария Уткина", "Яна Смирнова", "Николай Громов"];
    public string Captain => _captains[Focus.Current.Id % _captains.Length];
    public string FirstOfficer => _officers[Focus.Current.Id % _officers.Length];
    public int Attendants => 4 + Focus.Current.Passengers / 100;
}
