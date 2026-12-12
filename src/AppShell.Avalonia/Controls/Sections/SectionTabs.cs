namespace AppShell.Avalonia.Controls.Sections;

using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;

internal sealed class SectionTabs
{
    private readonly Dictionary<TabItem, IDisposable[]> _tabBindings = new();

    private readonly AppShell _shell;

    internal SectionTabs(AppShell shell)
    {
        _shell = shell;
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
        tab.SetCurrentValue(TabItem.ContentProperty, section);
        var bindings = new List<IDisposable>(5)
        {
            tab.Bind(TabItem.IconProperty, section.GetObservable(ShellSection.IconProperty)),
            tab.Bind(TabItem.IconTemplateProperty, section.GetObservable(ShellSection.IconTemplateProperty)),
            tab.Bind(AutomationProperties.NameProperty, section.GetObservable(AutomationProperties.NameProperty)),
            tab.Bind(Control.IsEnabledProperty, section.GetObservable(TabbedPage.IsTabEnabledProperty))
        };
        if (_shell.ItemTemplate is { } itemTemplate)
        {
            tab.SetCurrentValue(TabItem.HeaderProperty, item);
            tab.SetCurrentValue(TabItem.HeaderTemplateProperty, itemTemplate);
        }
        else if (_shell.NavigationItemTemplate is { } navigationTemplate && item is not null)
        {
            tab.SetCurrentValue(TabItem.HeaderProperty, new ShellNavigationItem(item, section));
            tab.SetCurrentValue(TabItem.HeaderTemplateProperty, navigationTemplate);
        }
        else
        {
            tab.SetCurrentValue(TabItem.HeaderTemplateProperty, null);
            bindings.Add(tab.Bind(TabItem.HeaderProperty, section.GetObservable(ShellSection.HeaderProperty)));
        }

        _tabBindings.Add(tab, bindings.ToArray());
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
