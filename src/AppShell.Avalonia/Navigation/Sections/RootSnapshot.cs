namespace AppShell.Avalonia.Navigation.Sections;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Pages;

internal sealed record RootSnapshot(ShellPageRequest Request, Func<Page, Action<Page>> Capture, Action<Page> Restore);
