namespace AppShell.Avalonia.Overlays.Modals;

public abstract partial record ModalPresentation
{
    /// <summary>Chooses a presentation on each side of a host width breakpoint.</summary>
    public sealed record Adaptive(double WideMinWidth, ModalPlacement Narrow, ModalPlacement Wide) : ModalPresentation;
}
