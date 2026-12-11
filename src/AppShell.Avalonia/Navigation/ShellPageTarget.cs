namespace AppShell.Avalonia.Navigation;

/// <summary>A registered page that accepts an input value.</summary>
public sealed class ShellPageTarget<TInput>
{
    public ShellPageTarget(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);
        ViewModelType = viewModelType;
    }

    internal Type ViewModelType { get; }
}

/// <summary>A registered page that accepts input and can return a result when it closes.</summary>
public sealed class ShellPageTarget<TInput, TResult>
{
    public ShellPageTarget(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);
        ViewModelType = viewModelType;
    }

    internal Type ViewModelType { get; }
}

/// <summary>The input value for this particular opening of a page.</summary>
public sealed class ShellPageInput<TInput>
{
    internal ShellPageInput(TInput value)
    {
        Value = value;
    }

    public TInput Value { get; }
}
