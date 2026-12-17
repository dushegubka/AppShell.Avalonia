namespace AppShell.Avalonia.Overlays.BottomSheets;

/// <summary>A resize command bound to a single presentation. A stale command cannot resize another sheet.</summary>
public interface IBottomSheetSession
{
    /// <summary>Return false when the sheet is inactive or the requested detent is unavailable.</summary>
    Task<bool> TrySetDetentAsync(int index, CancellationToken cancellationToken = default);
}
