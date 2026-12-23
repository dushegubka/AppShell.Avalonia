namespace AppShell.Avalonia.Controls.Sections;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Presenters;
using global::Avalonia.Input;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

internal sealed class SectionTabs
{
    private readonly Dictionary<TabItem, IDisposable[]> _tabBindings = new();

    private readonly AppShell _shell;
    private Control[]? _recycling;
    private AppShellTabItem? _focused;

    internal SectionTabs(AppShell shell)
    {
        _shell = shell;
    }

    // TabControl synchronously refreshes the header containers when its edge changes.
    // Reuse only this pass, without keeping any removed section alive.
    internal void BeginPlacementChange(Panel panel)
    {
        _recycling = panel.Children.ToArray();
        if (panel.IsKeyboardFocusWithin &&
            TopLevel.GetTopLevel(panel)?.FocusManager.GetFocusedElement() is AppShellTabItem tab &&
            ReferenceEquals(tab.Parent, _shell))
        {
            _focused = tab;
        }
    }

    internal AppShellTabItem CreateTab(int index) =>
        _recycling is { } tabs && (uint)index < (uint)tabs.Length &&
        tabs[index] is AppShellTabItem { Parent: null } tab
            ? tab
            : new AppShellTabItem();

    internal void EndPlacementChange()
    {
        _recycling = null;
        if (_focused is not { } tab)
        {
            return;
        }

        _focused = null;
        Dispatcher.UIThread.Post(() =>
        {
            if (tab.IsAttachedToVisualTree() && TopLevel.GetTopLevel(tab)?.FocusManager.GetFocusedElement() is null)
            {
                tab.Focus(NavigationMethod.Tab);
            }
        }, DispatcherPriority.Loaded);
    }

    internal void UpdateLayout()
    {
        if (_shell.ItemsPanelRoot is not { } panel)
        {
            return;
        }

        foreach (var child in panel.Children)
        {
            if (child is AppShellTabItem tab)
            {
                tab.UpdateLayout(_shell);
            }
        }
    }

    internal void RefreshRealizedTabs()
    {
        for (var index = 0; index < _shell.ItemsView.Count; index++)
        {
            var item = _shell.ItemsView[index];
            if (_shell.ContainerFromIndex(index) is TabItem tab && _shell.Sections.ResolveSection(item) is { } section)
            {
                ConfigureTab(tab, item, section);
            }
        }
    }

    internal void ConfigureTab(TabItem tab, object? item, ShellSection section)
    {
        ClearTabBindings(tab);
        tab.SetCurrentValue(ContentControl.ContentProperty, section);
        if (_shell.UsesGroupedMenu || _shell.Menu.Host?.UsesCustomMenu == true)
        {
            // A code template can set Content directly, without a binding to clear on detachment.
            ReleasePresentedControl(tab, section.Icon);
            ReleasePresentedControl(tab, section.Header);
            ReleasePresentedControl(tab, section.Badge);
            tab.SetCurrentValue(HeaderedContentControl.HeaderTemplateProperty, null);
            tab.SetCurrentValue(HeaderedContentControl.HeaderProperty, null);
            return;
        }

        var bindings = new List<IDisposable>(5)
        {
            tab.Bind(TabItem.IconProperty, section.GetObservable(Page.IconProperty)),
            tab.Bind(TabItem.IconTemplateProperty, section.GetObservable(Page.IconTemplateProperty)),
            tab.Bind(AutomationProperties.NameProperty, section.GetObservable(AutomationProperties.NameProperty))
        };
        if (section.Group is null)
        {
            bindings.Add(tab.Bind(InputElement.IsEnabledProperty,
                section.GetObservable(TabbedPage.IsTabEnabledProperty)));
        }
        else
        {
            tab.SetCurrentValue(InputElement.IsEnabledProperty, section.IsAvailable);
        }

        if (_shell.ItemTemplate is { } itemTemplate)
        {
            tab.SetCurrentValue(HeaderedContentControl.HeaderProperty, item);
            tab.SetCurrentValue(HeaderedContentControl.HeaderTemplateProperty, itemTemplate);
        }
        else if ((_shell.Menu.Host?.Presenter?.ItemTemplate ?? _shell.CurrentLayout?.ItemTemplate ??
                     _shell.NavigationItemTemplate) is { } navigationTemplate &&
                 item is not null)
        {
            tab.SetCurrentValue(HeaderedContentControl.HeaderProperty, new ShellNavigationItem(item, section));
            tab.SetCurrentValue(HeaderedContentControl.HeaderTemplateProperty, navigationTemplate);
        }
        else
        {
            tab.SetCurrentValue(HeaderedContentControl.HeaderTemplateProperty, null);
            bindings.Add(tab.Bind(HeaderedContentControl.HeaderProperty, section.GetObservable(Page.HeaderProperty)));
        }

        if (tab is AppShellTabItem shellTab)
        {
            shellTab.UpdateLayout(_shell);
        }

        _tabBindings.Add(tab, bindings.ToArray());
    }

    private static void ReleasePresentedControl(TabItem tab, object? value)
    {
        if (value is Control control && control.GetVisualParent() is ContentPresenter presenter &&
            ReferenceEquals(presenter.Content, control) && tab.IsVisualAncestorOf(presenter))
        {
            presenter.SetCurrentValue(ContentPresenter.ContentProperty, null);
        }
    }

    internal void ClearTabBindings(TabItem tab)
    {
        if (_tabBindings.Remove(tab, out var bindings))
        {
            foreach (var binding in bindings)
            {
                binding.Dispose();
            }
        }
    }
}
