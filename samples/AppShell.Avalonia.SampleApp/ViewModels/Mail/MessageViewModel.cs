namespace AppShell.Avalonia.SampleApp.ViewModels.Mail;

using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Registration;

public sealed class MessageViewModel
{
    private readonly IRegionNavigation _navigation;

    public MessageViewModel(ShellPageInput<MailMessage> input, IRegionNavigation navigation)
    {
        Message = input.Value;
        _navigation = navigation;
    }

    public MailMessage Message { get; }

    public Task OpenAttachment() => _navigation.PushAsync(Message);

    public Task ShowDetails() => _navigation.Session.Dialogs.ConfirmAsync(Message.Body);
}
