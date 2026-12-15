namespace AppShell.Avalonia.Atlas.Views.Radio;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Atlas.ViewModels.Radio;

[AppShellPage<SignalViewModel>]
public sealed partial class SignalPage : ContentPage
{
    public SignalPage()
    {
        InitializeComponent();
    }
}
