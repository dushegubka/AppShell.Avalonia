namespace AppShell.Avalonia.Navigation.Events.Delivery;

using System.Runtime.CompilerServices;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using Sections;
using Pages;
using Session;

/// <summary>Page identity is weak and local to the session. Capture the key before the page scope is released.</summary>
internal sealed class DestinationCatalog
{
    private readonly ConditionalWeakTable<Page, PageIdentity> _identities = new();
    private readonly NavigationContext _session;
    private long _nextId;

    internal DestinationCatalog(NavigationContext session)
    {
        _session = session;
    }

    internal static ShellSectionId? Id(NavigationPage? section) =>
        (section as ShellSection)?.Id is { } id ? new ShellSectionId(id) : null;

    internal ShellPageInstanceId GetInstanceId(Page page) => Identity(page).Id;

    internal PageDestination? Current(NavigationPage? section)
    {
        return section is not null && NavigationContext.ActivePageOf(section) is { } page
            ? Describe(section, page, section.ModalStack.Count != 0)
            : null;
    }

    internal void RememberKey(Page page, ShellPageKey key) => Identity(page).Key = key;

    internal void ClearReleasedKey(Page page)
    {
        if (_identities.TryGetValue(page, out var identity))
        {
            identity.Key = null;
        }
    }

    private PageIdentity Identity(Page page)
    {
        if (!_identities.TryGetValue(page, out var identity))
        {
            identity = new PageIdentity(new ShellPageInstanceId(++_nextId));
            _identities.Add(page, identity);
        }

        return identity;
    }

    internal PageDestination Describe(NavigationPage section, Page page, bool modal = false, bool removed = false)
    {
        var identity = Identity(page);
        var key = _session.Pages.GetOptions(page)?.Key ?? (removed ? identity.Key : null);
        var content = (page as ContentPage)?.Content;
        var viewModel = content is Control control
            ? page.DataContext ?? control.DataContext
            : content ?? page.DataContext;
        return new PageDestination(identity.Id, Id(section), key, viewModel?.GetType(), modal);
    }
}
