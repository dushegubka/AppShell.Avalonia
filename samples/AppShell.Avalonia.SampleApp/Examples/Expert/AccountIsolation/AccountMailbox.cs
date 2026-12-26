namespace AppShell.Avalonia.SampleApp.Examples.Expert.AccountIsolation;

using global::AppShell.Avalonia.Navigation.Session;

internal sealed class AccountMailbox
{
    private readonly AppShellSession _session;

    public AccountMailbox(AppShellSession session)
    {
        _session = session;
    }

    internal int Sent { get; private set; }

    internal void SendReminder(string message)
    {
        _session.Toasts.Notify(message, TimeSpan.FromSeconds(8));
        Sent++;
    }
}
