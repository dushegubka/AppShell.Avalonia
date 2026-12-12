namespace AppShell.Avalonia.Overlays.Modals;

using global::Avalonia;
using global::Avalonia.Collections;
using global::Avalonia.Input;
using global::AppShell.Avalonia.Overlays.Dismissal;

/// <summary>Dismissal defaults for one presentation type on one shell.</summary>
public sealed class ModalOptions : AvaloniaObject
{
    internal const ModalDismissal DialogDefaults = ModalDismissal.Back | ModalDismissal.Escape |
                                                   ModalDismissal.CloseButton | ModalDismissal.Shortcut;

    public static readonly StyledProperty<ModalDismissal> DismissOnProperty =
        AvaloniaProperty.Register<ModalOptions, ModalDismissal>(nameof(DismissOn), ModalDismissal.All);

    public ModalDismissal DismissOn
    {
        get => GetValue(DismissOnProperty);
        set => SetValue(DismissOnProperty, value);
    }

    /// <summary>Additional shortcuts. Unmodified Escape is reserved for the Escape flag.</summary>
    public AvaloniaList<KeyGesture> DismissGestures { get; } = [];
}
