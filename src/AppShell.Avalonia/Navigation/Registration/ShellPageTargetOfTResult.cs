namespace AppShell.Avalonia.Navigation.Registration;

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
