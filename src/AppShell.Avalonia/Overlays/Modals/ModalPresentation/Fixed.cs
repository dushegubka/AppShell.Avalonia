namespace AppShell.Avalonia.Overlays;

public abstract partial record ModalPresentation
{
    internal sealed record Fixed(ModalPlacement Placement) : ModalPresentation;
}
