namespace AppShell.Avalonia.Navigation.Events;

using Pages;
using Sections;

/// <summary>Metadata for a page. No page, scope or ViewModel reference is captured by the shell.</summary>
public readonly record struct PageDestination(
    ShellPageInstanceId InstanceId,
    ShellSectionId? Section,
    ShellPageKey? Key,
    Type? ViewModelType,
    bool IsModal);
