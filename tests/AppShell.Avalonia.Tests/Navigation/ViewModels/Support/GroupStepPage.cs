namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;

[AppShellPage<GroupStep>(RestoreKey = "step")]
internal sealed class GroupStepPage : ContentPage
{
    public GroupStepPage(GroupStep step)
    {
        DataContext = step;
    }
}
