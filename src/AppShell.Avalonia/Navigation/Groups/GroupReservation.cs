namespace AppShell.Avalonia.Navigation.Groups;

internal readonly struct GroupReservation : IDisposable
{
    private readonly ShellPageGroup? _group;

    internal GroupReservation(ShellPageGroup? group)
    {
        _group = group;
    }

    internal bool Accepted => _group is not null;

    public void Dispose()
    {
        if (_group is not null)
        {
            _group.ReleaseReservation();
        }
    }
}
