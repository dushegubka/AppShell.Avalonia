namespace AppShell.Avalonia.Controls.Layouts;

using global::Avalonia;
using global::Avalonia.Collections;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;

/// <summary>Applies the selected width rule and routes Back to menus opened in this shell.</summary>
internal sealed class ShellMenu
{
    private readonly AppShell _shell;
    private LayoutRules<NavigationLayout>? _layouts;
    private bool _changingLayout;

    internal ShellMenu(AppShell shell)
    {
        _shell = shell;
    }

    internal NavigationMenuHost? Host { get; private set; }
    internal NavigationLayout? CurrentLayout => _layouts?.Current;

    internal AvaloniaList<NavigationLayout> Layouts =>
        (_layouts ??=
            new LayoutRules<NavigationLayout>(static rule => rule.MinWidth, () => UpdatePlacement(rulesChanged: true)))
        .Rules;

    internal void Connect(INameScope scope)
    {
        // Tab containers consult the host when it first hands the headers to a menu.
        Host = NavigationMenuHost.Connect(_shell, scope);
        Host?.Apply();
    }

    internal void Disconnect()
    {
        Host?.Dispose();
        Host = null;
    }

    internal bool CanDismiss => Host?.GroupOpen == true || HasOpenMenu;

    internal NavigationResult? Dismiss()
    {
        if (Host?.BackInGroup() == true)
        {
            return NavigationResult.Completed;
        }

        if (_openMenus is not { Count: > 0 })
        {
            return null;
        }

        var top = _openMenus[^1];
        top.Dismiss();
        return top.IsOpen ? NavigationResult.Rejected : NavigationResult.Completed;
    }

    private List<NavigationMenuHost>? _openMenus;
    internal bool HasOpenMenu => _openMenus is { Count: > 0 };

    internal void MenuOpened(NavigationMenuHost menu)
    {
        (_openMenus ??= []).Add(menu);
        _shell.AttachedSession?.Publish();
    }

    internal void MenuClosed(NavigationMenuHost menu)
    {
        _openMenus?.Remove(menu);
        _shell.AttachedSession?.Publish();
    }

    internal void DismissSectionMenus()
    {
        Host?.SelectionChanged();
        if (_openMenus is { Count: > 0 })
        {
            _openMenus[^1].Dismiss();
        }
    }

    internal void OnPropertyChanged(AvaloniaProperty property)
    {
        if (property == AppShell.HandleSystemBackProperty)
        {
            Host?.UpdateRailBackHandling();
            return;
        }

        if (property == AppShell.IsNavigationEffectivelyVisibleProperty)
        {
            Host?.Apply();
            return;
        }

        var railChanged = property == AppShell.IsRailExpandedProperty && _shell.IsSideRail &&
                          _shell.IsNavigationEffectivelyVisible;
        if (!_changingLayout && (railChanged || property == AppShell.NavigationMenuProperty ||
                                 property == AppShell.NavigationLabelsProperty ||
                                 property == AppShell.IsNavigationFloatingProperty ||
                                 property == TabControl.TabStripPlacementProperty))
        {
            ApplyMenu();
        }
        else if (property == Visual.BoundsProperty || property == AppShell.IsAdaptiveProperty ||
                 property == AppShell.WideLayoutMinWidthProperty)
        {
            UpdatePlacement();
        }
    }

    internal void UpdateMenuClass() =>
        _shell.SetMenuClass(_shell.HasGroups || _shell.NavigationMenu is not null || _layouts?.Rules.Count > 0);

    internal void UpdatePlacement(bool rulesChanged = false)
    {
        // Changing TabControl's layout during attachment can suppress the first section template.
        // Wait for the first measured width before applying an adaptive side.
        if (_shell.IsAdaptive && _shell.Bounds.Width <= 0)
        {
            if (_layouts is not null)
            {
                UpdateMenuClass();
            }

            return;
        }

        var previous = CurrentLayout;
        var changed = _layouts?.Select(_shell.IsAdaptive ? _shell.Bounds.Width : -1) == true;
        var placement = CurrentLayout?.Placement ??
                        (!_shell.IsAdaptive ? Dock.Top :
                            _shell.Bounds.Width >= _shell.WideLayoutMinWidth ? Dock.Left : Dock.Bottom);
        if (!changed && !rulesChanged && _shell.FallbackTabStripPlacement == placement)
        {
            if (_shell.NavigationMenu is NavigationMenu.Drawer or NavigationMenu.Launcher)
            {
                Host?.UpdateDrawerLength();
            }
            else if (_shell.NavigationMenu == NavigationMenu.Grid)
            {
                Host?.UpdateGridHeight();
            }

            return;
        }

        _changingLayout = true;
        try
        {
            if (changed)
            {
                _shell.CoerceValue(AppShell.NavigationMenuProperty);
                _shell.CoerceValue(AppShell.NavigationLabelsProperty);
                _shell.CoerceValue(AppShell.IsNavigationFloatingProperty);
            }

            // Preserve explicit placements and bindings at their original priority.
            _shell.FallbackTabStripPlacement = placement;
        }
        finally
        {
            _changingLayout = false;
        }

        if (!ReferenceEquals(previous?.ItemTemplate, CurrentLayout?.ItemTemplate))
        {
            _shell.Tabs.RefreshRealizedTabs();
        }

        ApplyMenu();
    }

    private void ApplyMenu()
    {
        UpdateMenuClass();
        if (Host is not null)
        {
            Host.Apply();
            _shell.Tabs.UpdateLayout();
        }
    }
}
