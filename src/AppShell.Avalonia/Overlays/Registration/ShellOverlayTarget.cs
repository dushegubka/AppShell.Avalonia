namespace AppShell.Avalonia.Overlays.Registration;

/// <summary>The registered view and typed contract of an interactive overlay.</summary>
public sealed class ShellOverlayTarget<TInput, TResult>
{
    public ShellOverlayTarget(Type viewType)
    {
        ArgumentNullException.ThrowIfNull(viewType);
        ViewType = viewType;
    }

    internal Type ViewType { get; }
}
