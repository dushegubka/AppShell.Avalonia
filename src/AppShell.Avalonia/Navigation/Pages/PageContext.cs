namespace AppShell.Avalonia.Navigation.Pages;

/// <summary>The input value for this particular opening of a page.</summary>
public sealed class PageContext<TInput>
{
    internal PageContext(TInput value)
    {
        Input = value;
    }

    public TInput Input { get; }
}
