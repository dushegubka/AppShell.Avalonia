namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;

[AppShellPage<GroupStepViewModel>(RestoreKey = "step")]
internal sealed class GroupStepPage : ContentPage
{
    public GroupStepPage(GroupStepViewModel step)
    {
        DataContext = step;
    }
}
