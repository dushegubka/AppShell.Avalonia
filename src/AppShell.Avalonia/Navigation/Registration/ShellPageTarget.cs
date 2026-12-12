namespace AppShell.Avalonia.Navigation.Registration;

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
