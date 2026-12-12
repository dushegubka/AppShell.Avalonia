namespace AppShell.Avalonia.Overlays.Modals;

internal readonly record struct NestedModalRequest(
    OverlayPresentation Owner,
    ParentModalVisibility ParentVisibility,
    bool IsFixedDialog);
