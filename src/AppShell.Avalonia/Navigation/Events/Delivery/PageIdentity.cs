namespace AppShell.Avalonia.Navigation.Events.Delivery;

using Pages;

internal sealed class PageIdentity
{
    internal PageIdentity(ShellPageInstanceId id)
    {
        Id = id;
    }

    internal ShellPageInstanceId Id { get; }
    internal ShellPageKey? Key { get; set; }
}
