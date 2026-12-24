namespace AppShell.Avalonia.SampleApp.Views.Rename;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.SampleApp.ViewModels.Rename;

[AppShellView<RenameViewModel>]
public sealed partial class RenameForm : UserControl
{
    public RenameForm() => InitializeComponent();
}
