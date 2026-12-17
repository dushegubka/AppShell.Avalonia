namespace AppShell.Avalonia.Clinic.Views.Work;

using System.Windows.Input;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Clinic.ViewModels.Work;

public sealed partial class WorkView : UserControl
{
    public WorkView() : this(null)
    {
    }

    internal WorkView(ICommand? openWindow)
    {
        OpenWindow = openWindow;
        InitializeComponent();
        Loaded += (_, _) =>
        {
            if (DataContext is WorkListViewModel { Module: Module.People } && TopLevel.GetTopLevel(this) is Window)
            {
                Query.Focus();
            }
        };
    }

    public ICommand? OpenWindow { get; }
}
