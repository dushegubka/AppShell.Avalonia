namespace AppShell.Avalonia.Navigation.DeepLinks;

/// <summary>Converts between named URI parameters and a typed input without reflection.</summary>
public sealed class DeepLinkBinding<T>
{
    public DeepLinkBinding(Func<DeepLinkValues, T> read, Action<DeepLinkValues, T>? write = null)
    {
        Read = read ?? throw new ArgumentNullException(nameof(read));
        Write = write;
    }

    internal Func<DeepLinkValues, T> Read { get; }
    internal Action<DeepLinkValues, T>? Write { get; }
}
