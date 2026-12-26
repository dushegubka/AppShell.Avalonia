namespace AppShell.Avalonia.SampleApp.Examples.Expert.WorkspaceIde;

using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static IdeSurface;

internal sealed class IdeWorkspace : Grid, IAsyncDisposable
{
    private readonly AppShellSession _session = new();
    private readonly string _name;
    private readonly Button _files = new() { Content = Pick("Файлы", "Files") };
    private readonly Button _history = new() { Content = Pick("История", "History") };
    private readonly TextBlock _saved;
    private string _title;

    internal IdeWorkspace(string name, string title)
    {
        _name = name;
        _title = title;
        _saved = Label(title);
        var shell = new AppShell
        {
            Session = _session,
            HandleSystemBack = false,
            IsAdaptive = false,
            Items =
            {
                Section("files", _files, Files()),
                Section("history", _history, History())
            },
            SelectedIndex = 0
        };

        _files.Click += async (_, _) => await SelectSectionAsync("files");
        _history.Click += async (_, _) => await SelectSectionAsync("history");
        _files.Classes.Add("primary");
        RowDefinitions = new RowDefinitions("Auto,*");
        RowSpacing = 6;
        Children.Add(Pair(_files, _history));
        SetRow(shell, 1);
        Children.Add(shell);
    }

    private static ShellSection Section(string id, Button tab, Control content)
    {
        var section = new ShellSection
        {
            Id = id, Header = tab.Content, Content = Page(content), PageTransition = null
        };
        NavigationPage.SetHasNavigationBar(section, false);
        AppShell.SetIsNavigationVisible(section, false);
        return section;
    }

    private async Task SelectSectionAsync(string id)
    {
        var result = await _session.Navigation.SelectSectionAsync(new ShellSectionId(id));
        if (result != NavigationResult.Completed)
            return;

        _files.Classes.Set("primary", id == "files");
        _history.Classes.Set("primary", id == "history");
    }

    private Control Files() => Column(
        Label(_name + Pick(" / файлы", " / files"), 18),
        Label(Pick("Измените заголовок, откройте просмотр и перейдите в историю. Затем переключите проект.",
            "Edit the title, preview the page and open History. Then switch projects.")),
        Label(Pick("index.html · сохранённый заголовок", "index.html · saved title"), 16), _saved,
        Action(Pick("Открыть index.html", "Open index.html"), OpenEditorAsync, true));

    private Task OpenEditorAsync()
    {
        var editor = new IdeEditor(_name, _title, value =>
        {
            _title = value;
            _saved.Text = value;
        }, () => _session.Navigation.GoBackAsync());
        return _session.Navigation.PushAsync(new ShellPageRequest(Page(editor)));
    }

    private Control History() => Column(
        Label(_name + Pick(" / история", " / history"), 18),
        Label(Pick("Коммит № 42 · Обновление главной страницы", "Commit #42 · Update landing page")),
        Label(Pick("Откройте коммит и переключите проект. При возврате вы увидите тот же коммит.",
            "Open the commit, switch projects and return to find the same commit.")),
        Action(Pick("Открыть коммит № 42", "Open commit #42"), OpenCommitAsync, true));

    private Task OpenCommitAsync()
    {
        var details = Column(
            Label(_name + Pick(" · Коммит № 42", " · Commit #42"), 18),
            Label(Pick("Изменён файл index.html", "Modified file: index.html")),
            Label(Pick("− Добро пожаловать", "− Welcome")),
            Label("+ " + _title, 16),
            Action(Pick("К истории", "Back to history"), () => _session.Navigation.GoBackAsync()));
        return _session.Navigation.PushAsync(new ShellPageRequest(Page(details)));
    }

    public ValueTask DisposeAsync() => _session.DisposeAsync();
}
