namespace AppShell.Avalonia.Tests.Platform;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;

internal static class PenInput
{
    internal static void Drag(Window window, Point start, Vector delta)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        window.MouseMove(start);
        var target = window.InputHitTest(start)!;
        using var pen = new Pointer(Pointer.GetNextFreeId(), PointerType.Pen, true);
        pen.Capture(target);
        var down = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed);
        var move = new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.Other);
        var up = new PointerPointProperties(RawInputModifiers.None, PointerUpdateKind.LeftButtonReleased);
        target.RaiseEvent(new PointerPressedEventArgs(target, pen, window, start, 10, down, KeyModifiers.None));
        target.RaiseEvent(new PointerEventArgs(InputElement.PointerMovedEvent, target, pen, window,
            start + delta, 40, move, KeyModifiers.None));
        // A gesture capture routes the release to the recognizer instead of the original control.
        if (pen.Captured is { } captured)
        {
            captured.RaiseEvent(new PointerReleasedEventArgs(captured, pen, window, start + delta, 50, up,
                KeyModifiers.None, MouseButton.Left));
        }
    }
}
