namespace AppShell.Avalonia.SampleApp.Examples.StateLabs;

using global::Avalonia.Controls;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::AppShell.Avalonia.Overlays.Registration;
using Microsoft.Extensions.DependencyInjection;

[AppShellOverlay<LabPeopleModel>(Name = "LabPeople")]
internal sealed class LabPeopleView : UserControl
{
    public LabPeopleView()
    {
        Content = LabUi.Panel(LabUi.Heading(Pick("Выбор сотрудника", "Choose a colleague")),
            LabUi.Label(Pick("Предпросмотр · конструктор без параметров", "Preview · parameterless constructor")));
    }

    [ActivatorUtilitiesConstructor]
    public LabPeopleView(LabPeopleModel form)
    {
        DataContext = form;
        var panel = LabUi.Panel(LabUi.Heading(Pick("Выбор сотрудника", "Choose a colleague")),
            LabUi.Label($"DI · LabPeopleModel · StaffDirectory #{form.Directory.Id}"));
        foreach (var member in form.Members)
        {
            panel.Children.Add(LabUi.Button(member, () => form.Select(member)));
        }

        panel.Children.Add(LabUi.Button(Pick("Отмена", "Cancel"), form.Cancel));
        Content = panel;
    }
}
