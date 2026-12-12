namespace AppShell.Avalonia.Navigation.Groups;

/// <summary>Per-page access to a service owned and disposed by the group.</summary>
public sealed class ShellGroupState<T> where T : class
{
    internal ShellGroupState(ShellPageGroup group, T value)
    {
        Group = group;
        Value = value;
    }

    public ShellPageGroup Group { get; }
    public T Value { get; }
}
