namespace AppShell.Avalonia.Tests.Navigation.Regions;

using global::AppShell.Avalonia.Navigation.Results;

internal sealed class RegionPickerViewModel
{
    public RegionPickerViewModel(ShellPageContext<int, string> context)
    {
        Context = context;
    }

    public ShellPageContext<int, string> Context { get; }
}
