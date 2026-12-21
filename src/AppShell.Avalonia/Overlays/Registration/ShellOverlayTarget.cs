namespace AppShell.Avalonia.Overlays.Registration;

using global::Avalonia.Controls;

/// <summary>The registered view and typed contract of an interactive overlay.</summary>
public sealed class ShellOverlayTarget<TInput, TResult>
{
    private const string InvalidViewType = "An overlay view type must be a concrete Avalonia control.";

    public ShellOverlayTarget(Type viewType)
    {
        ArgumentNullException.ThrowIfNull(viewType);
        if (!typeof(Control).IsAssignableFrom(viewType) || viewType.IsAbstract || viewType.ContainsGenericParameters)
        {
            throw new ArgumentException(InvalidViewType, nameof(viewType));
        }

        ViewType = viewType;
    }

    internal Type ViewType { get; }
}
