namespace AppShell.Avalonia.Overlays.Registration;

using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class OverlayScopeContext
{
    private const string MissingOverlayContext =
        "Open the view through its registered AppShell overlay target to supply its input.";

    public NavigationContext? Owner { get; set; }
    public object? Data { get; set; }

    public OverlayContext<TInput, TResult> GetData<TInput, TResult>() =>
        Data as OverlayContext<TInput, TResult> ?? throw new InvalidOperationException(MissingOverlayContext);
}
