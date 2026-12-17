namespace AppShell.Avalonia.Clinic.Presentation;

using global::AppShell.Avalonia.Clinic.ViewModels;
using global::AppShell.Avalonia.Clinic.ViewModels.Work;
using global::AppShell.Avalonia.Clinic.Views.Visit;
using global::AppShell.Avalonia.Clinic.Views.Work;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::Avalonia;
using global::Avalonia.Automation;
using global::Avalonia.Controls;

/// <summary>One set of destinations per role. AppShell activates each root only on demand.</summary>
public sealed class ClinicSections : IDisposable
{
    private readonly Dictionary<ShellSectionId, Module> _modules = [];
    private readonly Dictionary<Module, WorkListViewModel> _pages = [];
    private readonly MainViewModel _desk;

    public ClinicSections(MainViewModel desk)
    {
        _desk = desk;
        var home = WorkspaceAccess.Home(desk.Role);
        Items = Enum.GetValues<Module>()
            .Where(item => item != Module.Inside && WorkspaceAccess.Allows(desk.Role, item))
            .OrderBy(item => item != home)
            .Select(Create).ToList();

        var root = desk.Directory ? Module.Desk : home;
        var target = Items.Single(section => section.Id == Address(root).Value);
        foreach (var section in Items)
        {
            if (section != target)
            {
                section.BackTarget = target;
            }
        }
    }

    public IReadOnlyList<ShellSection> Items { get; }

    public Module? Current => _desk.Navigation.Session.Navigation.Current.Section is { } id &&
                              _modules.TryGetValue(id, out var module)
        ? module
        : null;

    public static ShellSectionId Address(Module module) => new(module.ToString());

    public void Refresh()
    {
        if (Current is { } module && _pages.TryGetValue(module, out var page))
        {
            page.Refresh();
        }
    }

    private ShellSection Create(Module module)
    {
        var address = Address(module);
        _modules.Add(address, module);
        var section = new ShellSection
        {
            Id = address.Value,
            Header = module.Text(),
            PageTransition = null,
            RootPageRequest = new ShellPageRequest(_ => ValueTask.FromResult(CreateRoot(module)))
        };
        AutomationProperties.SetName(section, module.Text());
        if (IconKey(module) is { } icon)
        {
            section.Icon = Application.Current!.FindResource(icon);
        }

        return section;
    }

    private ShellPageContent CreateRoot(Module module)
    {
        var page = new ContentPage();
        NavigationPage.SetHasNavigationBar(page, false);
        if (module == Module.Desk)
        {
            page.Content = new DeskView { DataContext = _desk };
            AppShell.SetBackHandler(page, _desk.Panes.BackCommand);
        }
        else
        {
            var model = new WorkListViewModel(_desk, module);
            _pages.Add(module, model);
            page.Content = new WorkView { DataContext = model };
            model.Refresh();
        }

        return new ShellPageContent(page);
    }

    private static string? IconKey(Module module) => module switch
    {
        Module.Desk => "I.Day",
        Module.People or Module.Team => "I.People",
        Module.Inbox => "I.Bell",
        Module.Observe => "I.Pulse",
        Module.Boards => "I.Committee",
        Module.Visits => "I.Home",
        Module.Ward => "I.Bed",
        Module.Pharmacy => "I.Pill",
        Module.Law or Module.Audit => "I.Shield",
        Module.Papers => "I.File",
        Module.Metrics => "I.Chart",
        Module.Sync => "I.Cloud",
        _ => null
    };

    public void Dispose()
    {
        foreach (var model in _pages.Values)
        {
            model.Dispose();
        }

        _pages.Clear();
    }
}
