namespace AppShell.Avalonia.SampleApp.Views.Playground;

using System;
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
    private readonly StackPanel _rows = new();
    private readonly List<(string Title, string Body, string Date)> _notes = [];
    private readonly Action<string> _log;

    internal NotesView(Action<string> log)
    {
        _log = log;
        Reset();
    }

    internal int Count => _notes.Count;

    internal void Reset()
    {
        _notes.Clear();
        _notes.Add((Pick("План релиза", "Release plan"), Pick("Задачи, изменения, сроки", "Tasks, changes, deadlines"),
            "16.01.2025"));
        _notes.Add((Pick("Идеи для функций", "Feature ideas"), Pick("Список и краткие заметки", "List and brief notes"),
            "14.01.2025"));
        _notes.Add((Pick("Архитектура", "Architecture"),
            Pick("Навигация, модули, структура", "Navigation, modules, structure"), "10.01.2025"));
        ShowList();
    }

    private void ShowList()
    {
        _rows.Children.Clear();
        var create = new Button
            { Content = Pick("＋  Создать", "＋  New"), HorizontalAlignment = HorizontalAlignment.Right };
        create.Classes.Add("primary");
        create.Click += (_, _) => Edit(-1);
        var heading = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        DockPanel.SetDock(create, Dock.Right);
        heading.Children.Add(create);
        heading.Children.Add(new TextBlock
        {
            Text = Pick("Заметки", "Notes"), FontSize = 23, FontWeight = FontWeight.Bold,
            VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis
        });
        _rows.Children.Add(heading);
        for (var index = 0; index < _notes.Count; index++)
        {
            var note = _notes[index];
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
            row.SizeChanged += (_, e) => date.IsVisible = e.NewSize.Width >= 350;
            var button = new Button
            {
                Content = row, HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(4, 15), Background = Brushes.Transparent, BorderThickness = new Thickness(0)
            };
            var position = index;
            button.Click += (_, _) => Edit(position);
            _rows.Children.Add(button);
            _rows.Children.Add(new Border { Background = Brush.Parse("#E2E4ED"), Height = 1 });
        }

        Content = new ScrollViewer { Content = _rows, Padding = new Thickness(20) };
    }

    private void Edit(int index)
    {
        var title = new TextBox { Text = index < 0 ? "" : _notes[index].Title };
        var body = new TextBox
        {
            Text = index < 0 ? "" : _notes[index].Body, AcceptsReturn = true, MinHeight = 78,
            TextWrapping = TextWrapping.Wrap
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
            _notes.Insert(0, (title.Text.Trim(), body.Text ?? "", DateTime.Now.ToString("dd.MM.yyyy")));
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
                    new WrapPanel { Children = { save, cancel } }
                }
            }
        };
    }
}
