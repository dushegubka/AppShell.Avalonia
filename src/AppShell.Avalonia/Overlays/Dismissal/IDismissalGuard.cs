namespace AppShell.Avalonia.Overlays.Dismissal;

/// <summary>Optional check for user dismissal. Completion and owner teardown bypass this check.</summary>
public interface IDismissalGuard
{
    /// <summary>Set during content creation. Later changes are rejected.</summary>
    Func<OverlayDismissRequest, ValueTask<bool>>? CanDismissAsync { get; set; }
}
