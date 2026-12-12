namespace AppShell.Avalonia.Overlays.Modals;

public abstract partial record ModalPresentation
{
    private ModalPresentation()
    {
    }

    public static ModalPresentation Dialog { get; } = new Fixed(ModalPlacement.Dialog);
    public static ModalPresentation BottomSheet { get; } = new Fixed(ModalPlacement.BottomSheet);
}
