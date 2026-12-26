namespace AppShell.Avalonia.SampleApp.Examples.Expert.WorkspaceIde;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Pages;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static IdeSurface;

internal sealed class IdeEditor : ScrollViewer
{
    private readonly NavigationRegion _source = new();
    private readonly NavigationRegion _preview = new();
    private readonly TextBox _input;

    private readonly TextBlock _status = Label(Pick(
        "Обновите заголовок и нажмите «Просмотр». Переключите проект, чтобы проверить черновик.",
        "Edit the title and press Preview. Switch projects to test draft retention."));

    private readonly Action<string> _onSaved;
    private string _saved;

    internal IdeEditor(string workspace, string initial, Action<string> onSaved, Func<Task> close)
    {
        _saved = initial;
        _onSaved = onSaved;
        _input = new TextBox { Text = initial, MaxLength = 72 };
        _input.TextChanged += (_, _) => _status.Text = _input.Text == _saved
            ? Pick("Совпадает с файлом", "Matches saved file")
            : Pick("Черновик изменён. Нажмите «Просмотр», чтобы обновить страницу.",
                "Unsaved edits. Press Preview to refresh the page.");

        var toolbar = new WrapPanel
        {
            Children =
            {
                Action(Pick("Просмотр", "Preview"), PreviewAsync, true),
                Action(Pick("Сохранить", "Save"), SaveAsync),
                Action(Pick("Отменить правки", "Discard"), DiscardAsync),
                Action(Pick("Закрыть файл", "Close file"), async () =>
                {
                    if (_input.Text != _saved)
                    {
                        _status.Text = Pick("Сначала сохраните или отмените правки.",
                            "Save or discard your edits first.");
                        return;
                    }

                    await close();
                })
            }
        };
        foreach (var child in toolbar.Children)
            child.Margin = new Thickness(0, 0, 5, 5);
        var source = Host(_source);
        var preview = Host(_preview);
        var panes = new Grid { ColumnSpacing = 10, RowSpacing = 8, Children = { source, preview } };
        panes.SizeChanged += (_, args) =>
        {
            var wide = args.NewSize.Width >= 510;
            if (wide == (panes.ColumnDefinitions.Count == 2))
                return;
            panes.ColumnDefinitions = new ColumnDefinitions(wide ? "*,*" : "*");
            panes.RowDefinitions = new RowDefinitions(wide ? "Auto" : "Auto,Auto");
            Grid.SetRow(preview, wide ? 0 : 1);
            Grid.SetColumn(preview, wide ? 1 : 0);
        };
        Content = Column(Label(workspace + " / index.html", 18), toolbar, panes, _status);
        Loaded += async (_, _) =>
        {
            if (_source.Current.CurrentContent is not null)
                return;
            var body = Column(Label(Pick("Код · <title>", "Source · <title>"), 16), _input);
            await _source.ReplaceStackAsync(new ShellPageRequest(Page(body)));
            await PreviewAsync();
        };
    }

    private static NavigationPage Host(NavigationRegion region)
    {
        var host = new NavigationPage { Height = 109 };
        NavigationPage.SetHasNavigationBar(host, false);
        AppShell.SetRegion(host, region);
        return host;
    }

    private async Task PreviewAsync()
    {
        var body = Column(Label(Pick("Страница", "Page"), 16),
            Label(Pick("Заголовок: ", "Title: ") + _input.Text));
        var page = Page(new Border
        {
            Background = Brush.Parse("#EEF1FF"), Padding = new Thickness(10),
            CornerRadius = new CornerRadius(8), Child = body
        });
        await _preview.ReplaceStackAsync(new ShellPageRequest(page));
        if (_input.Text != _saved)
            _status.Text = Pick(
                "Откройте «Историю» или перейдите в другой проект. При возврате черновик останется здесь.",
                "Open History or switch projects. Your draft will be here when you return.");
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(_input.Text))
        {
            _status.Text = Pick("Введите заголовок перед сохранением.", "Enter a title before saving.");
            return;
        }

        _saved = _input.Text;
        _onSaved(_saved);
        await PreviewAsync();
        _status.Text = Pick("Сохранено: ", "Saved: ") + _saved;
    }

    private async Task DiscardAsync()
    {
        _input.Text = _saved;
        await PreviewAsync();
        _status.Text = Pick("Исходный заголовок восстановлен.", "Saved title restored.");
    }
}
