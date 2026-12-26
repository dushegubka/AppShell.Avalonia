namespace AppShell.Avalonia.SampleApp.Views.Showcase;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using static global::AppShell.Avalonia.SampleApp.Views.Showcase.ShowcaseUi;
using global::AppShell.Avalonia.SampleApp.Examples;
using global::Avalonia.Styling;

public sealed class ShowcaseView : UserControl, IAsyncDisposable
{
    private readonly ContentControl _demo = new()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch
    };

    private readonly TextBlock _title = Label(Pick("Почта", "Mail"), 18);
    private readonly TextBlock _separator = Label("/", 17, false, Secondary);
    private readonly TextBlock _inspectorTitle = Label(Pick("Инспектор", "Inspector"), 14, true, Brushes.White);
    private readonly Button _inspector;
    private readonly Button _mail;
    private readonly Button _back;
    private readonly Button _split;
    private readonly Button _picker;
    private readonly MailWorkspace _workspace = new();

    public ShowcaseView()
    {
        Background = Brushes.White;
        _back = IconButton(Back, Pick("Назад", "Back"), GoBack);
        _picker = ActionButton(Row(Label(Pick("Витрина", "Showcase"), 18), Icon(Down)), ShowMenu);
        _mail = IconButton(Envelope, Pick("Входящие", "Inbox"), ShowMail);
        _mail.BorderThickness = new Thickness(1);
        _mail.BorderBrush = Line;
        _mail.Background = Brush.Parse("#F8F9FD");
        _inspector = ActionButton(Row(Icon(Terminal, Brushes.White), _inspectorTitle),
            _workspace.ToggleInspector, true);
        _split = IconButton("M2,3 H22 V21 H2 Z M12,3 V21", Pick("Переключить вид почты", "Switch mail layout"),
            _workspace.ToggleSplit);

        var header = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto,*,Auto"),
            ColumnSpacing = 6,
            Children =
            {
                _back,
                _picker.Place(1),
                _separator.Place(2),
                _title.Place(3),
                Row(_mail, _inspector, _split).Place(4)
            }
        };
        var bar = new Border
        {
            BorderBrush = Line,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(10, 10),
            Child = header
        };
        var workspace = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            Children = { bar, _demo.Place(row: 1) }
        };
        Content = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light, Child = workspace };
        _workspace.Changed += RefreshHeader;
        SizeChanged += (_, _) => RefreshHeader();
        ShowMail();
    }

    private void ShowMenu()
    {
        var menu = new MenuFlyout();
        Add(Pick("Почта", "Mail"), ShowMail);
        Add(Pick("Рабочее пространство", "Workspace"),
            () => Show(Pick("Рабочее пространство", "Workspace"), (TopLevel.GetTopLevel(this) as MainWindow)?.Workspace ?? new MainView()));
        Recipe(Pick("Регистрация", "Sign up"), RecipeId.Signup);
        Recipe(Pick("Окно документа", "Document window"), RecipeId.DocumentWindow);
        Recipe(Pick("Четыре стороны", "Four edges"), RecipeId.FourEdges);
        Recipe(Pick("Приоритет уведомлений", "Toast priority"), RecipeId.ToastPriority);
        Recipe(Pick("Две области", "Two regions"), RecipeId.TwoRegions);
        Recipe(Pick("Дерево разделов", "Section tree"), RecipeId.SectionTree);
        Recipe(Pick("Адаптивный адрес", "Adaptive address"), RecipeId.AdaptiveAddress);
        menu.ShowAt(_picker);
        return;

        void Recipe(string name, RecipeId id) => Add(name, () => Show(name, RecipeFactory.Create(id)));

        void Add(string name, Action open)
        {
            var item = new MenuItem { Header = name };
            item.Click += (_, _) => open();
            menu.Items.Add(item);
        }
    }

    private void ShowMail()
    {
        Show(Pick("Почта", "Mail"), _workspace);
    }

    private void Show(string name, Control view)
    {
        _title.Text = name;
        var old = _demo.Content;
        _demo.Content = view;
        if (!ReferenceEquals(old, view))
        {
            _ = ReleaseAsync(old);
        }
        RefreshHeader();
    }

    internal bool TryBack()
    {
        if (_demo.Content == _workspace && !_workspace.CanGoBack)
        {
            return false;
        }

        GoBack();
        return true;
    }

    private ValueTask ReleaseAsync(object? previous)
    {
        if (previous is MainView legacy && TopLevel.GetTopLevel(this) is not MainWindow)
        {
            return legacy.Session.DisposeAsync();
        }

        if (previous != _workspace && previous is IAsyncDisposable disposable)
        {
            return disposable.DisposeAsync();
        }

        return ValueTask.CompletedTask;
    }

    public async ValueTask DisposeAsync()
    {
        _workspace.Changed -= RefreshHeader;
        var old = _demo.Content;
        _demo.Content = null;
        await ReleaseAsync(old);
        await _workspace.DisposeAsync();
    }

    private void GoBack()
    {
        if (_demo.Content != _workspace)
            ShowMail();
        else if (_workspace.CanGoBack)
            _workspace.Back();
        else
            ShowMenu();
    }

    private void RefreshHeader()
    {
        var mail = _demo.Content == _workspace;
        var width = Bounds.Width;
        var narrow = width < 515;
        var reading = mail && _workspace.CanGoBack;
        _back.IsVisible = reading || !narrow || !mail;
        _picker.IsVisible = !reading || !narrow;
        _title.IsVisible = !narrow || reading;
        _separator.IsVisible = !narrow;
        if (mail)
            _title.Text = narrow && reading ? Pick("Входящие", "Inbox") : Pick("Почта", "Mail");
        _inspector.IsVisible = mail && !narrow;
        _inspectorTitle.IsVisible = width >= 620;
        _split.IsVisible = mail && width >= 650;
        _mail.IsVisible = !mail || !narrow;
    }
}
