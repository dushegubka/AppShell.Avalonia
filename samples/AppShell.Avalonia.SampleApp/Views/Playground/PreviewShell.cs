namespace AppShell.Avalonia.SampleApp.Views.Playground;

using System;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using System.Collections.Generic;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Controls.Shapes;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using Shell = global::AppShell.Avalonia.Controls.AppShell;
using System.Linq;

internal sealed class PreviewShell
{
    private readonly NotesView _notes;
    private readonly StackPanel _folders = new() { Spacing = 8 };
    private readonly StackPanel _overview = new() { Spacing = 12 };
    private readonly CheckBox _compact = new() { Content = Pick("Компактный список", "Compact list") };
    private readonly CheckBox _dates = new() { Content = Pick("Показывать даты", "Show dates"), IsChecked = true };
    private readonly SectionGroup _library = new() { Header = Pick("Блокнот", "Notebook") };
    private readonly SectionGroup _tools = new() { Header = Pick("Инструменты", "Tools") };
    private readonly TextBlock _summary = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Action<string> _log;

    internal Shell Host { get; } = new()
    {
        Session = new AppShellSession(), IsAdaptive = true, HandleSystemBack = false, Background = Brushes.White
    };

    internal PreviewShell(Action<string> log)
    {
        _log = log;
        _notes = new NotesView(log);
        Add("notes", Pick("Заметки", "Notes"), NotesView.Document, _notes);
        Add("folders", Pick("Папки", "Folders"), "M1 4 H9 L12 7 H23 V21 H1 Z",
            Page(Pick("Папки", "Folders"), _folders));
        Add("overview", Pick("Обзор", "Overview"), "M4 22 V13 M11 22 V7 M18 22 V1",
            Page(Pick("Обзор", "Overview"), _overview));
        Add("settings", Pick("Параметры", "Settings"),
            "M1 5 H6 M12 5 H23 M6 2 H12 V8 H6 Z M1 17 H13 M19 17 H23 M13 14 H19 V20 H13 Z",
            Page(Pick("Параметры", "Settings"), new StackPanel
            {
                Spacing = 8,
                Children =
                {
                    _compact, _dates,
                    new TextBlock { Text = Pick("Пороги меню", "Menu breakpoints"), FontWeight = FontWeight.Bold },
                    _summary
                }
            }));
        _compact.IsCheckedChanged += (_, _) => ApplySettings();
        _dates.IsCheckedChanged += (_, _) => ApplySettings();
        LoadPages();
        Host.SelectedIndex = 0;
        Host.SelectionChanged += (_, e) =>
        {
            if (e.Source != Host || Host.SelectedItem is not ShellSection section)
                return;
            if (section.Id is "folders" or "overview")
                LoadPages();
            _log($"SelectionChanged • {section.Header}");
        };
        Host.NavigationFailed += (_, exception) => _log(exception.Message);
    }

    private void ApplySettings()
    {
        _notes.SetAppearance(_compact.IsChecked == true, _dates.IsChecked == true);
        _log(Pick("Изменены параметры списка", "List settings updated"));
    }

    private void LoadPages()
    {
        _folders.Children.Clear();
        _overview.Children.Clear();
        var all = new Button
        {
            Content = Pick("Все заметки", "All notes"), HorizontalAlignment = HorizontalAlignment.Stretch
        };
        all.Click += (_, _) => OpenFolder(null);
        _folders.Children.Add(all);
        _overview.Children.Add(new TextBlock
        {
            Text = $"{Pick("Всего заметок", "Total notes")}  •  {_notes.Count}",
            FontSize = 18, FontWeight = FontWeight.SemiBold
        });
        for (var index = 0; index < _notes.Folders.Count; index++)
        {
            var folder = index;
            var count = _notes.CountIn(folder);
            var name = _notes.Folders[folder];
            var choose = new Button
            {
                Content = $"{name}   ·   {count}", HorizontalAlignment = HorizontalAlignment.Stretch
            };
            choose.Click += (_, _) => OpenFolder(folder);
            _folders.Children.Add(choose);
            _overview.Children.Add(new TextBlock { Text = name });
            _overview.Children.Add(new ProgressBar { Maximum = _notes.Count, Value = count, Height = 8 });
        }

        var latest = new Button
        {
            Content = new TextBlock { Text = _notes.Latest, TextTrimming = TextTrimming.CharacterEllipsis },
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        latest.Click += (_, _) =>
        {
            _notes.OpenLatest();
            Host.SelectedIndex = 0;
        };
        _overview.Children.Add(new TextBlock
            { Text = Pick("Последняя заметка", "Most recent note"), FontWeight = FontWeight.Bold });
        _overview.Children.Add(latest);
    }

    private void OpenFolder(int? folder)
    {
        _notes.Browse(folder);
        Host.SelectedIndex = 0;
    }

    private static ScrollViewer Page(string title, Control body) => new()
    {
        Content = new StackPanel
        {
            Margin = new Thickness(20), Spacing = 16,
            Children = { new TextBlock { Text = title, FontSize = 23, FontWeight = FontWeight.Bold }, body }
        }
    };

    private void Add(string id, string name, string geometry, Control content)
    {
        var page = new ContentPage { Content = content };
        NavigationPage.SetHasNavigationBar(page, false);
        Host.Items.Add(new ShellSection
        {
            Id = id, Header = name, Content = page,
            Group = id is "folders" or "notes" ? _library : _tools,
            Icon = new Path
            {
                Data = Geometry.Parse(geometry), Width = 20, Height = 20, Stretch = Stretch.Uniform,
                Stroke = Brush.Parse("#494F69"), StrokeThickness = 1.8
            }
        });
    }

    internal void Update(IEnumerable<NavigationLayout> layouts)
    {
        if (Host.NavigationLayouts.SequenceEqual(layouts))
            return;

        Host.NavigationLayouts.Clear();
        Host.NavigationLayouts.AddRange(layouts);
        _summary.Text = string.Join("\n", Host.NavigationLayouts.Select(layout =>
            $"{Pick("от", "from")} {layout.MinWidth} DIP  ·  {layout.Menu}  ·  {layout.Placement}"));
    }

    internal void Reset()
    {
        Host.SelectedIndex = 0;
        Host.IsRailExpanded = false;
        _compact.IsChecked = false;
        _dates.IsChecked = true;
        _notes.Reset();
        LoadPages();
    }
}
