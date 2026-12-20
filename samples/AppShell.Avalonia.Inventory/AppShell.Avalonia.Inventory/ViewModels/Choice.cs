namespace AppShell.Avalonia.Inventory.ViewModels;

public sealed class Choice<T>
{
    public Choice(T value, string title)
    {
        Value = value;
        Title = title;
    }

    public T Value { get; }
    public string Title { get; }
    public override string ToString() => Title;
}
