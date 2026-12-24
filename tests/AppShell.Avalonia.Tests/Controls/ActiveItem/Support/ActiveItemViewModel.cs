namespace AppShell.Avalonia.Tests.Controls.ActiveItem.Support;

internal sealed class ActiveItemViewModel
{
    public ActiveItemViewModel(string id)
    {
        Id = id;
    }

    public string Id { get; }
}
