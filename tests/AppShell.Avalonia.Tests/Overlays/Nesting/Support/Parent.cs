namespace AppShell.Avalonia.Tests.Overlays.Nesting.Support;

using global::AppShell.Avalonia.Overlays;
using global::Avalonia.Controls;

internal sealed record Parent(
    OverlayContext<int, string> Context,
    TextBox Editor,
    Task<OverlayResult<string>> Pending);
