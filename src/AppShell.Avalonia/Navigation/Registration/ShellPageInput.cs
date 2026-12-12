namespace AppShell.Avalonia.Navigation;

/// <summary>The input value for this particular opening of a page.</summary>
public sealed class ShellPageInput<TInput>
{
    internal ShellPageInput(TInput value)
    {
        Value = value;
    }

    public TInput Value { get; }
}
