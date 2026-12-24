namespace AppShell.Avalonia.SampleApp.Views.Rename;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.SampleApp.ViewModels.Rename;

[AppShellView<NameSuggestionViewModel>]
public sealed partial class NameSuggestionView : UserControl
{
    public NameSuggestionView() => InitializeComponent();
}
