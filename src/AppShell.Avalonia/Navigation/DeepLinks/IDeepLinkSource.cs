namespace AppShell.Avalonia.Navigation.DeepLinks;

/// <summary>Optional navigation capability for a window with a link router.</summary>
public interface IDeepLinkSource
{
    ShellDeepLinks Links { get; }
}
