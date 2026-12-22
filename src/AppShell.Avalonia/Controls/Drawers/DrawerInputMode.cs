namespace AppShell.Avalonia.Controls.Drawers;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Input;
using global::Avalonia.Interactivity;

/// <summary>One input preference per window, independent of which drawer layout is active.</summary>
internal sealed class DrawerInputMode
{
    private static readonly AttachedProperty<DrawerInputMode?> _modeProperty =
        AvaloniaProperty.RegisterAttached<TopLevel, DrawerInputMode?>("DrawerInputMode", typeof(DrawerInputMode));

    private DrawerInputMode(TopLevel window)
    {
        window.AddHandler(InputElement.PointerPressedEvent, OnPointer, RoutingStrategies.Tunnel, true);
        window.AddHandler(InputElement.PointerMovedEvent, OnPointer, RoutingStrategies.Tunnel, true);
    }

    internal bool IsDirect { get; private set; } = OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();

    internal event Action? Changed;

    internal static DrawerInputMode For(TopLevel window)
    {
        if (window.GetValue(_modeProperty) is { } existing)
        {
            return existing;
        }

        var mode = new DrawerInputMode(window);
        window.SetValue(_modeProperty, mode);
        return mode;
    }

    private void OnPointer(object? sender, PointerEventArgs args)
    {
        var direct = args.Pointer.Type is PointerType.Touch or PointerType.Pen;
        if (IsDirect == direct)
        {
            return;
        }

        IsDirect = direct;
        Changed?.Invoke();
    }
}
