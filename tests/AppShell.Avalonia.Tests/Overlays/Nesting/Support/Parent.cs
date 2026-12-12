namespace AppShell.Avalonia.Tests.Overlays.Nesting.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed record Parent(
    OverlayContext<int, string> Context,
    TextBox Editor,
    Task<OverlayResult<string>> Pending);
