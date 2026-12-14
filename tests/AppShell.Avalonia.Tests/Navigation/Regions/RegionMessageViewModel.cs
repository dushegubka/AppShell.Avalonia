namespace AppShell.Avalonia.Tests.Navigation.Regions;

using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Registration;

internal sealed class RegionMessageViewModel : IDisposable
{
    public RegionMessageViewModel(ShellPageInput<int> input, IRegionNavigation navigation)
    {
        Number = input.Value;
        Navigation = navigation;
    }

    public int Number { get; }
    public IRegionNavigation Navigation { get; }
    public bool Released { get; private set; }

    public void Dispose() => Released = true;
}
