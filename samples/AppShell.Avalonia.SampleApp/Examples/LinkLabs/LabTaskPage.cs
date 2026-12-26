namespace AppShell.Avalonia.SampleApp.Examples.LinkLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Registration;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

[AppShellPage<LabTaskViewModel>]
[DeepLink("/projects/{ProjectId:int}/tasks/{TaskId:int}")]
internal sealed class LabTaskPage : ContentPage
{
    public LabTaskPage(LabTaskViewModel model)
    {
        DataContext = model;
        var task = model.Task;
        Content = LinkLabsFactory.Card(Pick($"Задача № {task.TaskId}", $"Task #{task.TaskId}"),
            Pick($"Проект {task.ProjectId}", $"Project {task.ProjectId}"));
    }
}
