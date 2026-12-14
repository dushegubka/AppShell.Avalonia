namespace AppShell.Avalonia.SampleApp.ViewModels.Mail;

public sealed record MailMessage(
    string Sender,
    string Subject,
    string Body,
    string Attachment,
    string FirstLine,
    string SecondLine);
