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
    private readonly Grid _stage = new() { ClipToBounds = true };
    private readonly Border _choices;
    private Control? _demo;
    private MainView? _workspaceView;
    private bool _ownsWorkspace;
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
        _picker = ActionButton(Row(Label(Pick("Выбрать демо", "Choose demo"), 15, true, Accent), Icon(Down, Accent)),
            ToggleChoices);
        _picker.Background = Brush.Parse("#EFEDFF");
        _picker.Padding = new Thickness(12, 8);
        _choices = CreateChoices();
        _mail = IconButton(Envelope, Pick("Входящие", "Inbox"), Inbox);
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
        KeyDown += (_, args) =>
        {
            if (_choices.IsVisible && args.Key == global::Avalonia.Input.Key.Escape)
            {
                CloseChoices();
                args.Handled = true;
            }
        };
        _stage.Children.Add(_workspace);
        var workspace = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            Children = { bar, _stage.Place(row: 1), _choices.Place(row: 1) }
        };
        Content = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light, Child = workspace };
        _workspace.Changed += RefreshHeader;
        SizeChanged += (_, _) => RefreshHeader();
        ShowMail();
    }

    private Border CreateChoices()
    {
        var list = new StackPanel { Spacing = 3 };
        Add(Pick("Почта", "Mail"), ShowMail);
        Add(Pick("Рабочее пространство", "Workspace"), ShowWorkspace);
        Recipe(Pick("Регистрация", "Sign up"), RecipeId.Signup);
        Recipe(Pick("Окно документа", "Document window"), RecipeId.DocumentWindow);
        Recipe(Pick("Четыре стороны", "Four edges"), RecipeId.FourEdges);
        Recipe(Pick("Приоритет уведомлений", "Toast priority"), RecipeId.ToastPriority);
        Recipe(Pick("Две области", "Two regions"), RecipeId.TwoRegions);
        Recipe(Pick("Дерево разделов", "Section tree"), RecipeId.SectionTree);
        Recipe(Pick("Адаптивный адрес", "Adaptive address"), RecipeId.AdaptiveAddress);

        var dismiss = ActionButton(Label(string.Empty), CloseChoices);
        dismiss.HorizontalAlignment = HorizontalAlignment.Stretch;
        dismiss.VerticalAlignment = VerticalAlignment.Stretch;
        dismiss.Background = Brush.Parse("#260E1231");
        dismiss.CornerRadius = new CornerRadius(0);
        dismiss.Focusable = false;
        return new Border
        {
            IsVisible = false,
            Child = new Grid
            {
                Children =
                {
                    dismiss,
                    new Border
                    {
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Top,
                        MaxWidth = 315,
                        Background = Brushes.White,
                        BorderBrush = Line,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(10),
                        Margin = new Thickness(8),
                        Padding = new Thickness(6),
                        Child = new ScrollViewer { Content = list }
                    }
                }
            }
        };

        void Recipe(string name, RecipeId id) => Add(name, () => Show(name, RecipeFactory.Create(id)));

        void Add(string name, Action open)
        {
            var button = ActionButton(Label(name, 15), open);
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.HorizontalContentAlignment = HorizontalAlignment.Left;
            button.Padding = new Thickness(15, 11);
            list.Children.Add(button);
        }
    }

    private void ToggleChoices()
    {
        if (_choices.IsVisible)
        {
            CloseChoices();
            return;
        }

        _choices.IsVisible = true;
        _stage.IsEnabled = false;
    }

    private void CloseChoices()
    {
        _choices.IsVisible = false;
        _stage.IsEnabled = true;
        _picker.Focus();
    }

    private void ShowWorkspace()
    {
        if (_workspaceView is null)
        {
            var owner = TopLevel.GetTopLevel(this) as MainWindow;
            _ownsWorkspace = owner is null;
            _workspaceView = owner?.Workspace ?? new MainView();
        }

        Show(Pick("Рабочее пространство", "Workspace"), _workspaceView);
    }

    private void Inbox()
    {
        ShowMail();
        _workspace.Inbox();
    }

    private void ShowMail() => Show(Pick("Почта", "Mail"), _workspace);

    private void Show(string name, Control view)
    {
        if (_choices.IsVisible)
            CloseChoices();

        _title.Text = name;
        if (_demo != view)
        {
            var previous = _demo;
            _demo = view;
            if (!_stage.Children.Contains(view))
                _stage.Children.Add(view);
            view.IsVisible = true;
            if (previous is MailWorkspace or MainView)
                previous.IsVisible = false;
            else if (previous is not null)
            {
                _stage.Children.Remove(previous);
                if (previous is IAsyncDisposable disposable)
                    _ = disposable.DisposeAsync();
            }
        }

        RefreshHeader();
    }

    internal bool TryBack()
    {
        if (!_choices.IsVisible && _demo == _workspace && !_workspace.CanGoBack)
            return false;

        GoBack();
        return true;
    }

    public async ValueTask DisposeAsync()
    {
        _workspace.Changed -= RefreshHeader;
        _stage.Children.Clear();
        if (_demo != _workspace && _demo is IAsyncDisposable disposable)
            await disposable.DisposeAsync();
        if (_ownsWorkspace && _workspaceView is not null)
            await _workspaceView.Session.DisposeAsync();
        await _workspace.DisposeAsync();
    }

    private void GoBack()
    {
        if (_choices.IsVisible)
            CloseChoices();
        else if (_demo != _workspace)
            ShowMail();
        else if (_workspace.CanGoBack)
            _workspace.Back();
        else
            ToggleChoices();
    }

    private void RefreshHeader()
    {
        var mail = _demo == _workspace;
        var width = Bounds.Width;
        var narrow = width < 515;
        var reading = mail && _workspace.CanGoBack;
        _back.IsVisible = reading || !narrow || !mail;
        _title.IsVisible = !narrow;
        _separator.IsVisible = !narrow;

        _inspector.IsVisible = mail && !narrow;
        _inspectorTitle.IsVisible = width >= 620;
        _split.IsVisible = mail && width >= 650;
        _mail.IsVisible = mail && !narrow;
    }
}
