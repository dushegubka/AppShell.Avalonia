namespace AppShell.Avalonia.Tests.Navigation.Regions;

using global::AppShell.Avalonia.Navigation.Pages;


internal sealed class RegionPickerViewModel
{
    public RegionPickerViewModel(PageContext<int, string> context)
    {
        Context = context;
    }

    public PageContext<int, string> Context { get; }
}
