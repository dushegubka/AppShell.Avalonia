namespace AppShell.Avalonia.Clinic.Views.Work;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Clinic.ViewModels.Work;

public sealed partial class WorkView : UserControl
{
    public WorkView()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is WorkListViewModel { Module: Module.People, Desk.Mobile: false })
            {
                Query.Focus();
            }
        };
    }
}
