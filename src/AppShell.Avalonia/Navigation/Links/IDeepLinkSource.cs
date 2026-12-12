namespace AppShell.Avalonia.Navigation.Links;

/// <summary>Optional navigation capability for a window with a link router.</summary>
public interface IDeepLinkSource
{
    ShellDeepLinks Links { get; }
}
