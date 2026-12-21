namespace AppShell.Avalonia.Navigation.Contracts;

/// <summary>Back navigation in the current window or region.</summary>
public interface IBackNavigator
{
    bool CanGoBack { get; }

    /// <summary>Handles overlays and the active branch. A refusal stops Back. Only NoHistory bubbles up.</summary>
    /// <remarks>A background request uses a waiting slot until the UI routes it. With zero slots,
    /// call on the UI thread for immediate processing or expect QueueFull.</remarks>
    Task<NavigationResult> GoBackAsync(CancellationToken cancellationToken = default);
}
