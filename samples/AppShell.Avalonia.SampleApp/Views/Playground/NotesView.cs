namespace AppShell.Avalonia.SampleApp.Views.Playground;

using System;
using System.Linq;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using System.Collections.Generic;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Controls.Shapes;

internal sealed class NotesView : UserControl
{
    internal const string Document = "M3 1 H13 L20 8 V23 H3 Z M13 1 V8 H20 M7 13 H16 M7 17 H16";
    private readonly string[] _folders = [Pick("Работа", "Work"), Pick("Проекты", "Projects")];
    private int? _filter;
    private bool _editing;
    private bool _compact;
    private bool _dates = true;
    private readonly List<(string Title, string Body, string Date, int Folder)> _notes = [];
    private readonly Action<string> _log;

    internal NotesView(Action<string> log)
    {
        _log = log;
        Reset();
    }

    internal int Count => _notes.Count;
    internal IReadOnlyList<string> Folders => _folders;
    internal int CountIn(int folder) => _notes.Count(note => note.Folder == folder);
    internal string Latest => _notes[0].Title;

    internal void Browse(int? folder)
    {
        _filter = folder;
        ShowList();
    }

    internal void SetAppearance(bool compact, bool dates)
    {
        _compact = compact;
        _dates = dates;
        if (!_editing)
            ShowList();
    }

    internal void OpenLatest() => Edit(0);

    internal void Reset()
    {
        _notes.Clear();
        _filter = null;
        _compact = false;
        _dates = true;
        _notes.Add((Pick("План релиза", "Release plan"), Pick("Задачи, изменения, сроки", "Tasks, changes, deadlines"),
            "16.01.2025", 0));
        _notes.Add((Pick("Идеи для функций", "Feature ideas"), Pick("Список и краткие заметки", "List and brief notes"),
            "14.01.2025", 1));
        _notes.Add((Pick("Архитектура", "Architecture"),
            Pick("Навигация, модули, структура", "Navigation, modules, structure"), "10.01.2025", 1));
        ShowList();
    }

    private void ShowList()
    {
        _editing = false;
        var rows = new StackPanel();
        var create = new Button
            { Content = Pick("＋  Создать", "＋  New"), HorizontalAlignment = HorizontalAlignment.Right };
        create.Classes.Add("primary");
        create.Click += (_, _) => Edit(-1);
        var heading = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        DockPanel.SetDock(create, Dock.Right);
        heading.Children.Add(create);
        heading.Children.Add(new TextBlock
        {
            Text = _filter is { } folder ? _folders[folder] : Pick("Заметки", "Notes"), FontSize = 23,
            FontWeight = FontWeight.Bold,
            VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis
        });
        rows.Children.Add(heading);
        if (_filter.HasValue)
        {
            var all = new Button { Content = Pick("Все заметки", "All notes") };
            all.Click += (_, _) => Browse(null);
            rows.Children.Add(all);
        }

        for (var index = 0; index < _notes.Count; index++)
        {
            var note = _notes[index];
            if (_filter.HasValue && _filter != note.Folder)
                continue;
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("32,*,Auto") };
            row.Children.Add(new Path
            {
                Data = Geometry.Parse(Document), Stroke = Brushes.DimGray, StrokeThickness = 1.8,
                Width = 18, Height = 21, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center
            });
            var info = new StackPanel { Spacing = 3 };
            info.Children.Add(new TextBlock
                { Text = note.Title, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            info.Children.Add(new TextBlock
            {
                Text = note.Body, Foreground = Brushes.DimGray, FontSize = 13,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            Grid.SetColumn(info, 1);
            row.Children.Add(info);
            var date = new TextBlock { Text = note.Date, FontSize = 13, Foreground = Brushes.DimGray };
            Grid.SetColumn(date, 2);
            row.Children.Add(date);
            row.SizeChanged += (_, e) => date.IsVisible = _dates && e.NewSize.Width >= 350;
            var button = new Button
            {
                Content = row, HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(4, _compact ? 6 : 15), Background = Brushes.Transparent,
                BorderThickness = new Thickness(0)
            };
            var position = index;
            button.Click += (_, _) => Edit(position);
            rows.Children.Add(button);
            rows.Children.Add(new Border { Background = Brush.Parse("#E2E4ED"), Height = 1 });
        }

        if (_filter is { } active && CountIn(active) == 0)
            rows.Children.Add(new TextBlock
                { Text = Pick("Папка пуста", "No notes in this folder"), Margin = new Thickness(0, 12) });
        Content = new ScrollViewer { Content = rows, Padding = new Thickness(20) };
    }

    private void Edit(int index)
    {
        _editing = true;
        var title = new TextBox { Text = index < 0 ? "" : _notes[index].Title };
        var body = new TextBox
        {
            Text = index < 0 ? "" : _notes[index].Body, AcceptsReturn = true, MinHeight = 78,
            TextWrapping = TextWrapping.Wrap
        };
        var folder = new ComboBox
        {
            ItemsSource = _folders, SelectedIndex = index < 0 ? _filter ?? 0 : _notes[index].Folder,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var save = new Button { Content = Pick("Сохранить", "Save"), IsEnabled = index >= 0 };
        save.Classes.Add("primary");
        title.TextChanged += (_, _) => save.IsEnabled = !string.IsNullOrWhiteSpace(title.Text);
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(title.Text))
                return;
            if (index >= 0)
                _notes.RemoveAt(index);
            _notes.Insert(0,
                (title.Text.Trim(), body.Text ?? "", DateTime.Now.ToString("dd.MM.yyyy"), folder.SelectedIndex));
            if (_filter.HasValue)
                _filter = folder.SelectedIndex;
            _log($"{Pick("Сохранено", "Saved")} • {title.Text}");
            ShowList();
        };
        var cancel = new Button { Content = Pick("Отмена", "Cancel") };
        cancel.Click += (_, _) => ShowList();
        Content = new ScrollViewer
        {
            Content = new StackPanel
            {
                Margin = new Thickness(16), Spacing = 8,
                Children =
                {
                    new TextBlock { Text = Pick("Заголовок", "Title") }, title,
                    new TextBlock { Text = Pick("Текст заметки", "Note text") }, body,
                    new TextBlock { Text = Pick("Папка", "Folder") }, folder,
                    new WrapPanel { Children = { save, cancel } }
                }
            }
        };
    }
}
