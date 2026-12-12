namespace AppShell.Avalonia.Overlays.Modals;

public abstract partial record ModalPresentation
{
    internal sealed record Fixed(ModalPlacement Placement) : ModalPresentation;
}
