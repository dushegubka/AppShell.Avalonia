namespace AppShell.Avalonia.Tests.Navigation.Regions;

using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Contracts;


internal sealed class RegionMessageViewModel : IDisposable
{
    public RegionMessageViewModel(PageContext<int> input, INavigator navigation)
    {
        Number = input.Input;
        Navigation = navigation;
    }

    public int Number { get; }
    public INavigator Navigation { get; }
    public bool Released { get; private set; }

    public void Dispose() => Released = true;
}
