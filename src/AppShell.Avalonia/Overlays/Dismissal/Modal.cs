namespace AppShell.Avalonia.Overlays.Dismissal;

using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Controls;

/// <summary>Per-form dismissal settings and input roles for custom templates.</summary>
public abstract class Modal : AvaloniaObject
{
    private protected Modal()
    {
    }

    public static readonly AttachedProperty<ModalDismissal?> DismissOnProperty =
        AvaloniaProperty.RegisterAttached<Modal, Control, ModalDismissal?>("DismissOn");

    public static readonly AttachedProperty<bool> IsBackdropProperty =
        AvaloniaProperty.RegisterAttached<Modal, Control, bool>("IsBackdrop");

    public static readonly AttachedProperty<bool> IsSurfaceProperty =
        AvaloniaProperty.RegisterAttached<Modal, Control, bool>("IsSurface");

    public static readonly AttachedProperty<ICommand?> DismissCommandProperty =
        AvaloniaProperty.RegisterAttached<Modal, Control, ICommand?>("DismissCommand");

    public static ModalDismissal? GetDismissOn(Control control) => control.GetValue(DismissOnProperty);

    public static void SetDismissOn(Control control, ModalDismissal? value) =>
        control.SetValue(DismissOnProperty, value);

    public static bool GetIsBackdrop(Control control) => control.GetValue(IsBackdropProperty);
    public static void SetIsBackdrop(Control control, bool value) => control.SetValue(IsBackdropProperty, value);

    public static bool GetIsSurface(Control control) => control.GetValue(IsSurfaceProperty);
    public static void SetIsSurface(Control control, bool value) => control.SetValue(IsSurfaceProperty, value);

    public static ICommand? GetDismissCommand(Control control) => control.GetValue(DismissCommandProperty);
}
