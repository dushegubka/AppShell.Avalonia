namespace AppShell.Avalonia.SampleApp.Views.Mail;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.SampleApp.ViewModels.Mail;

[AppShellPage<MessageViewModel>(RestoreKey = "mail.message")]
public sealed partial class MessagePage : ContentPage
{
    public MessagePage()
    {
        InitializeComponent();
    }
}
