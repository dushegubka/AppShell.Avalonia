namespace AppShell.Avalonia.Overlays.Dismissal;

[Flags]
public enum ModalDismissal
{
    None = 0,
    Back = 1 << 0,
    Escape = 1 << 1,
    Backdrop = 1 << 2,
    Swipe = 1 << 3,
    CloseButton = 1 << 4,
    Shortcut = 1 << 5,
    All = Back | Escape | Backdrop | Swipe | CloseButton | Shortcut
}
