namespace AppShell.Avalonia.Navigation.Contracts;

/// <summary>Back navigation in the current window or region.</summary>
public interface IBackNavigator
{
    bool CanGoBack { get; }

    /// <summary>Handles overlays and the active branch. A refusal stops Back. Only NoHistory bubbles up.</summary>
    Task<NavigationResult> GoBackAsync(CancellationToken cancellationToken = default);
}
