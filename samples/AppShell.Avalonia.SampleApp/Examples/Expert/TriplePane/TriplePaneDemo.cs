namespace AppShell.Avalonia.SampleApp.Examples.Expert.TriplePane;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Panes;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Session;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class TriplePaneDemo : UserControl
{
    private const double SharedWidth = 680;
    private readonly AppShellSession _session = new();
    private readonly NavigationRegion _projects = new();
    private readonly NavigationRegion _documents = new();
    private readonly NavigationRegion _editor = new();
    private readonly Dictionary<(string Project, string Document), string> _drafts = [];
    private readonly Button _back;
    private readonly TextBlock _hint;
    private readonly Grid _workspace;
    private bool _initialized;
    private string? _currentProject;

    internal TriplePaneDemo()
    {
        _workspace = CreateWorkspace();
        var page = Page(_workspace);
        var section = new ShellSection
        {
            Id = "notes", Header = Pick("Заметки", "Notes"), Content = page, PageTransition = null
        };
        AppShell.SetIsNavigationVisible(section, false);
        NavigationPage.SetHasNavigationBar(section, false);
        var shell = new AppShell
        {
            Session = _session, IsAdaptive = false, HandleSystemBack = false, PageTransition = null,
            Items = { section }, SelectedIndex = 0
        };

        _hint = Label(Pick("Выберите проект и документ. Измените текст и нажмите «Телефон».",
            "Choose a project and a document. Edit the text and select Phone."));
        _back = ActionButton(Pick("Назад", "Back"), async () => await _session.Navigation.GoBackAsync());
        _back.IsEnabled = false;
        var mode = new Button { Content = Pick("Телефон", "Phone"), MinWidth = 92 };
        mode.Click += (_, _) =>
        {
            var compact = double.IsPositiveInfinity(_workspace.MaxWidth);
            _workspace.MaxWidth = compact ? 340 : double.PositiveInfinity;
            mode.Content = compact ? Pick("Авто", "Auto") : Pick("Телефон", "Phone");
        };
        var toolbar = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8 };
        Grid.SetColumn(mode, 1);
        toolbar.Children.Add(_back);
        toolbar.Children.Add(mode);
        var body = new Grid
        {
            Margin = new Thickness(10), RowDefinitions = new RowDefinitions("Auto,Auto,*"), RowSpacing = 10
        };
        Grid.SetRow(toolbar, 1);
        Grid.SetRow(shell, 2);
        body.Children.Add(_hint);
        body.Children.Add(toolbar);
        body.Children.Add(shell);
        Content = new Border
        {
            Background = Brushes.White, BorderBrush = Brush.Parse("#D9DEEF"), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10), ClipToBounds = true, Child = body
        };
        _workspace.Loaded += async (_, _) =>
        {
            if (_initialized) return;
            _initialized = true;
            AppShell.SetBackHandler(page, Pane.GetGroup(_workspace)!.BackCommand);
            _session.Navigation.Changed += (_, snapshot) => _back.IsEnabled = snapshot.CanGoBack;
            await _projects.ReplaceStackAsync(new ShellPageRequest(ProjectList()));
            await ShowProjectAsync(trip: true, activate: false);
        };
        DetachedFromVisualTree += async (_, _) => await _session.DisposeAsync();
    }

    private Grid CreateWorkspace()
    {
        var projects = Host(_projects);
        var documents = Host(_documents);
        var editor = Host(_editor);
        var details = new Grid { ColumnDefinitions = new ColumnDefinitions("*,1.2*") };
        Grid.SetColumn(editor, 1);
        details.Children.Add(documents);
        details.Children.Add(editor);
        Pane.SetIsPrimary(documents, true);
        Pane.SetMinSharedWidth(editor, SharedWidth);
        var outer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,2.2*") };
        Grid.SetColumn(details, 1);
        outer.Children.Add(projects);
        outer.Children.Add(details);
        Pane.SetIsPrimary(projects, true);
        Pane.SetMinSharedWidth(details, SharedWidth);
        outer.SizeChanged += (_, args) =>
        {
            // Both groups collapse at the workspace breakpoint, even though the inner grid is narrower.
            var selected = Pane.GetState(editor)?.IsSelected == true;
            Pane.SetMinSharedWidth(editor, args.NewSize.Width >= SharedWidth ? 0 : SharedWidth);
            if (selected) Pane.GetState(editor)?.Select();
            _hint.Text = args.NewSize.Width >= SharedWidth
                ? Pick("Откройте билеты, измените текст и нажмите «Телефон».",
                    "Open Tickets, edit the text and select Phone.")
                : Pick("Откройте проект и документ. «Назад» вернёт к предыдущей панели.",
                    "Open a project and a document. Back returns to the previous pane.");
        };
        return outer;
    }

    private ContentPage ProjectList() =>
        Card(Pick("Проекты", "Projects"), Label(Pick("Выберите папку", "Choose a folder")),
            ActionButton(Pick("Поездка", "Trip"), () => ShowProjectAsync(trip: true)),
            ActionButton(Pick("Встреча", "Meeting"), () => ShowProjectAsync(trip: false)),
            ActionButton(Pick("Архив", "Archive"), () => _projects.PushAsync(new ShellPageRequest(
                Card(Pick("Прошлые проекты", "Past projects"), Label(Pick("Январь · выставка", "January · Exhibition")),
                    Label(Pick("Март · семинар", "March · Workshop")),
                    ActionButton(Pick("К папкам", "To folders"), () => _projects.GoBackAsync()))))));

    private async Task ShowProjectAsync(bool trip, bool activate = true)
    {
        var project = trip ? Pick("Поездка", "Trip") : Pick("Встреча", "Meeting");
        var plan = Pick("План", "Plan");
        var planText = trip ? Pick("Прибытие в 10:30", "Arrive at 10:30") : Pick("Сравнить сметы", "Compare estimates");
        var second = trip ? Pick("Билеты", "Tickets") : Pick("Итоги", "Minutes");
        var secondText =
            trip ? Pick("Поезд 41, вагон 8", "Train 41, coach 8") : Pick("Утвердили бюджет", "Budget approved");
        var list = Card(Pick("Документы", "Documents"), Label(project),
            ActionButton(plan, () => EditAsync(project, plan, planText)),
            ActionButton(second, () => EditAsync(project, second, secondText)),
            ActionButton(Pick("Сведения", "Details"), () => _documents.PushAsync(new ShellPageRequest(
                Card(Pick("Сведения о папке", "Folder details"), Label(project),
                    Label(trip ? Pick("Выезд 21 мая", "Departure: May 21") : Pick("Переговорная 5", "Room 5")),
                    ActionButton(Pick("К документам", "To documents"), () => _documents.GoBackAsync()))))));
        _workspace.IsEnabled = false;
        try
        {
            if (_currentProject != project) await EditAsync(project, plan, planText, false);
            var result = await _documents.ReplaceStackAsync(new ShellPageRequest(list)
            {
                Options = new PageOptions { ActivateRegion = activate }
            });
            if (result == NavigationResult.Completed) _currentProject = project;
        }
        finally
        {
            _workspace.IsEnabled = true;
        }
    }

    private Task EditAsync(string project, string document, string initialText, bool activate = true)
    {
        var key = (project, document);
        var caption = $"{project} · {document}";
        var field = new TextBox
        {
            AcceptsReturn = true, Height = 96, TextWrapping = TextWrapping.Wrap,
            Text = _drafts.GetValueOrDefault(key, initialText)
        };
        field.TextChanged += (_, _) => _drafts[key] = field.Text ?? "";
        var preview = ActionButton(Pick("Просмотр", "Preview"), () =>
            _editor.PushAsync(new ShellPageRequest(Card(Pick("Предпросмотр печати", "Print preview"),
                Label(caption), Label(field.Text ?? ""),
                Label(Pick("Нажмите «Назад» для правки.", "Use Back to edit."))))), true);
        return _editor.ReplaceStackAsync(new ShellPageRequest(Card(Pick("Редактор", "Editor"),
            Label(caption), field, preview))
        {
            Options = new PageOptions { ActivateRegion = activate }
        });
    }

    private static NavigationPage Host(NavigationRegion region)
    {
        var host = new NavigationPage { PageTransition = null };
        NavigationPage.SetHasNavigationBar(host, false);
        AppShell.SetRegion(host, region);
        return host;
    }

    private static ContentPage Card(string title, params Control[] children)
    {
        var stack = new StackPanel { Margin = new Thickness(12), Spacing = 10 };
        var heading = Label(title);
        heading.FontSize = 17;
        heading.FontWeight = FontWeight.SemiBold;
        heading.Foreground = Brush.Parse("#3730A3");
        stack.Children.Add(heading);
        foreach (var child in children) stack.Children.Add(child);
        return Page(new Border
        {
            Margin = new Thickness(3), CornerRadius = new CornerRadius(8), Background = Brush.Parse("#F5F6FF"),
            Child = new ScrollViewer { Content = stack }
        });
    }

    private static ContentPage Page(Control body)
    {
        var page = new ContentPage { Content = body };
        NavigationPage.SetHasNavigationBar(page, false);
        AppShell.SetIsNavigationVisible(page, false);
        return page;
    }

    private static TextBlock Label(string text) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#475569")
    };

    private static Button ActionButton(string caption, Func<Task> run, bool primary = false)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = caption, TextWrapping = TextWrapping.Wrap },
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center
        };
        if (primary) button.Classes.Add("primary");
        button.Click += async (_, _) => await run();
        return button;
    }
}
