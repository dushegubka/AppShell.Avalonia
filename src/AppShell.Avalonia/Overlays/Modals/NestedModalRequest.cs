namespace AppShell.Avalonia.Overlays.Modals;

using global::AppShell.Avalonia.Overlays.Hosting;

internal readonly record struct NestedModalRequest(
    OverlayPresentation Owner,
    ParentModalVisibility ParentVisibility,
    bool IsFixedDialog);
