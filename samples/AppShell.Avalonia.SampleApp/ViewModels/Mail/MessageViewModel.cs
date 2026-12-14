namespace AppShell.Avalonia.SampleApp.ViewModels.Mail;

using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Contracts;


public sealed class MessageViewModel
{
    private readonly INavigator _navigation;

    public MessageViewModel(PageContext<MailMessage> input, INavigator navigation)
    {
        Message = input.Input;
        _navigation = navigation;
    }

    public MailMessage Message { get; }

    public Task OpenAttachment() => _navigation.PushViewModelAsync(Message);

    public Task ShowDetails() => _navigation.Dialogs.ConfirmAsync(Message.Body);
}
