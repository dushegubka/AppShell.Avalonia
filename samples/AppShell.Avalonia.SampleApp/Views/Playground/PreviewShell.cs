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
    private readonly TextBlock _count = new();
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
        var folder = new Button
            { Content = Pick("Все заметки", "All notes"), HorizontalAlignment = HorizontalAlignment.Stretch };
        folder.Click += (_, _) => Host.SelectedIndex = 0;
        Add("folders", Pick("Папки", "Folders"), "M1 4 H9 L12 7 H23 V21 H1 Z", Page(Pick("Папки", "Folders"), folder));
        Add("overview", Pick("Обзор", "Overview"), "M4 22 V13 M11 22 V7 M18 22 V1",
            Page(Pick("Обзор", "Overview"), _count));
        Add("settings", Pick("Параметры", "Settings"),
            "M1 5 H6 M12 5 H23 M6 2 H12 V8 H6 Z M1 17 H13 M19 17 H23 M13 14 H19 V20 H13 Z",
            Page(Pick("Параметры", "Settings"), _summary));
        Host.SelectedIndex = 0;
        Host.SelectionChanged += (_, e) =>
        {
            if (e.Source != Host || Host.SelectedItem is not ShellSection section)
                return;
            _count.Text = $"{Pick("Заметок в блокноте", "Notes in notebook")} • {_notes.Count}";
            _log($"SelectionChanged • {section.Header}");
        };
        Host.NavigationFailed += (_, exception) => _log(exception.Message);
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
        _notes.Reset();
    }
}
