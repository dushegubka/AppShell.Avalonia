namespace AppShell.Avalonia.Navigation.Events;

using Regions;

/// <summary>A change in a descendant stack. Subscribe on a parent region or on the window.</summary>
public sealed record RegionNavigationEvent(NavigationRegionId Source, ShellNavigationEvent Event)
    : ShellNavigationEvent;
