namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::AppShell.Avalonia.Navigation;
using global::Avalonia.Controls;

[AppShellPage<GroupStep>]
internal sealed class GroupStepPage : ContentPage
{
    public GroupStepPage(GroupStep step)
    {
        DataContext = step;
    }
}
