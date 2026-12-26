namespace AppShell.Avalonia.SampleApp.Views.Playground;

using System;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using System.Collections.Generic;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;

internal sealed class LayoutEditor : StackPanel
{
    private readonly ComboBox _menu = Choice(Enum.GetValues<NavigationMenu>());

    private readonly ComboBox _placement = Choice(new[]
        { Pick("Слева", "Left"), Pick("Справа", "Right"), Pick("Сверху", "Top"), Pick("Снизу", "Bottom") });

    private readonly ComboBox _labels = Choice(new[]
        { Pick("Всегда", "Always"), Pick("При выборе", "Selected"), Pick("Скрыть", "Never") });

    private readonly TextBlock _hint = new()
    {
        TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#464C68"), FontSize = 13
    };

    private readonly CheckBox _floating = new() { Content = Pick("Плавающее меню", "Floating menu") };
    private const int MaximumWidth = 1920;
    private readonly List<(ComboBox Menu, NumericUpDown? Width)> _fields = [];
    private readonly StackPanel _thresholds = new() { Spacing = 6 };
    private readonly Button _add = new() { Content = Pick("＋  Порог", "＋  Breakpoint") };
    private readonly Dock[] _sides = [Dock.Left, Dock.Right, Dock.Top, Dock.Bottom];

    private static readonly NavigationMenu[] Presets =
        [NavigationMenu.Rail, NavigationMenu.Sidebar, NavigationMenu.Bar];

    private readonly Button[] _choices = new Button[3];
    private readonly List<NavigationLayout> _rules = [];
    private readonly Action<int?> _changed;
    private int _width = 960;
    private bool _updating;

    internal IReadOnlyList<NavigationLayout> Rules => _rules;
    internal NavigationLayout Active => _rules[ActiveIndex];
    private int ActiveIndex => _rules.FindLastIndex(rule => rule.MinWidth <= _width);

    internal LayoutEditor(Action<int?> changed)
    {
        Spacing = 10;
        Children.Add(new TextBlock { Text = Pick("Меню", "Menu"), FontSize = 21, FontWeight = FontWeight.Bold });
        Children.Add(new TextBlock { Text = Pick("Вид", "Type") });
        var kinds = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*"), ColumnSpacing = 6 };
        for (var i = 0; i < Presets.Length; i++)
        {
            var preset = Presets[i];
            var button = new Button
            {
                Content = new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        Diagram(preset),
                        new TextBlock { Text = preset.ToString(), HorizontalAlignment = HorizontalAlignment.Center }
                    }
                },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                Padding = new Thickness(4, 10)
            };
            button.Click += (_, _) => _menu.SelectedItem = preset;
            Grid.SetColumn(button, i);
            kinds.Children.Add(button);
            _choices[i] = button;
        }

        Children.Add(kinds);
        Children.Add(Row(Pick("Все виды", "All types") + " (15)", _menu));
        Children.Add(_hint);
        Children.Add(Row(Pick("Размещение", "Placement"), _placement));
        Children.Add(Row(Pick("Подписи", "Labels"), _labels));
        Children.Add(_floating);
        Children.Add(new Border { Background = Brush.Parse("#DDE1EC"), Height = 1 });
        Children.Add(new TextBlock
            { Text = Pick("Адаптивность", "Adaptive layout"), FontSize = 17, FontWeight = FontWeight.SemiBold });
        Children.Add(new TextBlock
        {
            Text = Pick("Минимальная ширина, DIP", "Minimum width, DIP"), FontSize = 13, Foreground = Brushes.DimGray
        });
        Children.Add(_thresholds);
        Children.Add(_add);
        _changed = changed;
        _add.Click += (_, _) => AddThreshold();
        Reset();
        _menu.SelectionChanged += (_, _) =>
        {
            if (!_updating && _menu.SelectedItem is NavigationMenu menu)
                ChangeMenu(ActiveIndex, menu);
        };
        _placement.SelectionChanged += (_, _) => Edit();
        _labels.SelectionChanged += (_, _) => Edit();
        _floating.IsCheckedChanged += (_, _) => Edit();
    }

    private static Grid Row(string name, Control editor) => Row(new TextBlock
        { Text = name, VerticalAlignment = VerticalAlignment.Center }, editor);

    private static Grid Row(Control label, Control editor)
    {
        Grid.SetColumn(editor, 1);
        return new Grid
            { ColumnDefinitions = new ColumnDefinitions("108,*"), ColumnSpacing = 6, Children = { label, editor } };
    }

    private static ComboBox Choice(Array values) => new()
        { ItemsSource = values, HorizontalAlignment = HorizontalAlignment.Stretch };

    private static Border Diagram(NavigationMenu menu)
    {
        var horizontal = menu == NavigationMenu.Bar;
        var symbols = new StackPanel
        {
            Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical, Spacing = 5,
            Margin = new Thickness(5)
        };
        for (var i = 0; i < 3; i++)
            symbols.Children.Add(new Border
            {
                Width = menu == NavigationMenu.Sidebar ? 16 : 5, Height = 5,
                CornerRadius = new CornerRadius(2), Background = Brush.Parse("#898EAD")
            });
        return new Border
        {
            Width = 54, Height = 42, BorderBrush = Brush.Parse("#C5CADB"), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4), Background = Brushes.White,
            Child = new Border
            {
                Background = Brush.Parse("#E5E7F1"), Child = symbols,
                HorizontalAlignment = horizontal ? HorizontalAlignment.Stretch : HorizontalAlignment.Left,
                VerticalAlignment = horizontal ? VerticalAlignment.Top : VerticalAlignment.Stretch
            }
        };
    }

    internal void Reset()
    {
        _rules.Clear();
        _rules.Add(Default(0, NavigationMenu.Bar));
        _rules.Add(Default(640, NavigationMenu.Rail));
        _rules.Add(Default(1100, NavigationMenu.Sidebar));
        RebuildRows();
    }

    private void RebuildRows()
    {
        _updating = true;
        _fields.Clear();
        _thresholds.Children.Clear();
        for (var index = 0; index < _rules.Count; index++)
            _thresholds.Children.Add(CreateRow(index));
        _add.IsEnabled = _rules.Count <= MaximumWidth;
        _updating = false;
    }

    private Grid CreateRow(int index)
    {
        var rule = _rules[index];
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("80,*,40"), ColumnSpacing = 5 };
        var menu = Choice(Enum.GetValues<NavigationMenu>());
        menu.SelectedItem = rule.Menu;
        menu.SelectionChanged += (_, _) =>
        {
            if (!_updating && menu.SelectedItem is NavigationMenu selected)
                ChangeMenu(index, selected);
        };
        Grid.SetColumn(menu, 1);
        row.Children.Add(menu);
        if (index == 0)
        {
            _fields.Add((menu, null));
            row.Children.Add(new TextBlock
            {
                Text = "0", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0)
            });
            return row;
        }

        var threshold = new NumericUpDown
        {
            ShowButtonSpinner = false, Increment = 20, FormatString = "0",
            Minimum = (decimal)_rules[index - 1].MinWidth + 1,
            Maximum = index + 1 < _rules.Count ? (decimal)_rules[index + 1].MinWidth - 1 : MaximumWidth,
            Value = (decimal)rule.MinWidth, ClipValueToMinMax = true
        };
        threshold.ValueChanged += (_, _) => MoveThreshold(index, threshold);
        threshold.LostFocus += (_, _) => threshold.Value ??= (decimal)_rules[index].MinWidth;
        _fields.Add((menu, threshold));
        row.Children.Add(threshold);

        var remove = new Button
        {
            Content = "×", FontSize = 20, Padding = new Thickness(0), MinWidth = 0,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        ToolTip.SetTip(remove, Pick("Удалить порог", "Remove breakpoint"));
        remove.Click += (_, _) =>
        {
            _rules.RemoveAt(index);
            RebuildRows();
            _changed(null);
        };
        Grid.SetColumn(remove, 2);
        row.Children.Add(remove);
        return row;
    }

    private void AddThreshold()
    {
        var width = _width;
        if (_rules[ActiveIndex].MinWidth == width)
        {
            var gap = 0;
            for (var i = 0; i < _rules.Count; i++)
            {
                var start = (int)_rules[i].MinWidth;
                var end = i + 1 < _rules.Count ? (int)_rules[i + 1].MinWidth : MaximumWidth + 1;
                if (end - start > gap)
                {
                    gap = end - start;
                    width = start + gap / 2;
                }
            }
        }

        var index = _rules.FindLastIndex(rule => rule.MinWidth < width) + 1;
        var previous = _rules[index - 1].Menu;
        var menu = previous == NavigationMenu.Rail ? NavigationMenu.Sidebar : NavigationMenu.Rail;
        _rules.Insert(index, Default(width, menu));
        RebuildRows();
        _changed(width);
    }

    private void MoveThreshold(int index, NumericUpDown field)
    {
        if (_updating || field.Value is not { } value)
            return;
        _updating = true;
        var width = Math.Clamp(Math.Round(value), field.Minimum, field.Maximum);
        field.Value = width;
        if ((double)width == _rules[index].MinWidth)
        {
            _updating = false;
            return;
        }

        var rule = _rules[index];
        _rules[index] = new NavigationLayout
        {
            MinWidth = (double)width, Menu = rule.Menu, Placement = rule.Placement,
            Labels = rule.Labels, IsFloating = rule.IsFloating, GroupDisplay = rule.GroupDisplay
        };
        if (index > 1)
            _fields[index - 1].Width!.Maximum = width - 1;
        if (index + 1 < _rules.Count)
            _fields[index + 1].Width!.Minimum = width + 1;
        _updating = false;
        _changed(rule.MinWidth == _width ? (int)width : null);
    }

    private static NavigationLayout Default(double width, NavigationMenu menu) => new()
    {
        MinWidth = width, Menu = menu, IsFloating = menu == NavigationMenu.Dock,
        Placement = menu switch
        {
            NavigationMenu.Tabs or NavigationMenu.MegaMenu or NavigationMenu.Segmented or NavigationMenu.Stepper
                or NavigationMenu.Grid => Dock.Top,
            NavigationMenu.Bar or NavigationMenu.Dock or NavigationMenu.Radial => Dock.Bottom,
            _ => Dock.Left
        },
        GroupDisplay = menu is NavigationMenu.Bar or NavigationMenu.Rail or NavigationMenu.Dock
            or NavigationMenu.Tabs or NavigationMenu.Segmented or NavigationMenu.Stepper
            ? GroupDisplay.Flat
            : GroupDisplay.Auto,
        Labels = menu == NavigationMenu.Rail ? NavigationLabels.Never : NavigationLabels.Always
    };

    private static string Description(NavigationMenu menu) => menu switch
    {
        NavigationMenu.Bar => Pick("Панель с иконками над подписями.", "A bar with icons above the labels."),
        NavigationMenu.Rail => Pick("Узкая полоса с иконками разделов.", "A narrow rail of section icons."),
        NavigationMenu.Sidebar => Pick("Боковая панель с названиями разделов.", "A wide sidebar with section names."),
        NavigationMenu.Tabs => Pick("Вкладки подчёркивают открытый раздел.", "An underline marks the active tab."),
        NavigationMenu.Drawer => Pick("Откройте выдвижную панель кнопкой меню.",
            "Use the menu button to open the drawer."),
        NavigationMenu.Dock => Pick("Панель поверх страницы всегда плавает.", "The dock always floats over the page."),
        NavigationMenu.Segmented => Pick("Равные сегменты для быстрого перехода.",
            "Equal segments for switching sections."),
        NavigationMenu.Tree => Pick("Раскрывайте группы независимо друг от друга.", "Expand several branches at once."),
        NavigationMenu.Stepper => Pick("Переход между пронумерованными шагами.", "Navigate between numbered steps."),
        NavigationMenu.Grid => Pick("Плитки разделов переносятся по ширине.",
            "Section tiles wrap as the width changes."),
        NavigationMenu.Launcher => Pick("Откройте меню и найдите раздел поиском.",
            "Open the launcher to search sections."),
        NavigationMenu.MegaMenu => Pick("Нажмите группу, чтобы увидеть столбцы разделов.",
            "Open a group to view its columns."),
        NavigationMenu.Accordion => Pick("При раскрытии группы соседняя закрывается.",
            "Opening one group collapses its sibling."),
        NavigationMenu.DualRail => Pick("Выберите группу, затем раздел во второй панели.",
            "Choose a group, then a section on the second rail."),
        NavigationMenu.Radial => Pick("Круговое меню переходит в столбцы в узком окне.",
            "The circular menu uses columns in narrow windows."),
        _ => throw new ArgumentOutOfRangeException(nameof(menu))
    };

    private void ChangeMenu(int index, NavigationMenu menu)
    {
        var width = (int)_rules[index].MinWidth;
        _rules[index] = Default(width, menu);
        _changed(index == ActiveIndex ? null : width == 0 ? 320 : width);
    }

    private void Edit()
    {
        if (_updating || _placement.SelectedIndex < 0 || _labels.SelectedIndex < 0)
            return;
        _rules[ActiveIndex] = new NavigationLayout
        {
            MinWidth = Active.MinWidth, Menu = Active.Menu, Placement = _sides[_placement.SelectedIndex],
            Labels = (NavigationLabels)_labels.SelectedIndex, IsFloating = _floating.IsChecked == true,
            GroupDisplay = Active.GroupDisplay
        };
        _changed(null);
    }

    internal void Refresh(int width)
    {
        _updating = true;
        _width = width;
        _menu.SelectedItem = Active.Menu;
        _hint.Text = Description(Active.Menu);
        _placement.SelectedIndex = Array.IndexOf(_sides, Active.Placement);
        _labels.SelectedIndex = (int)Active.Labels;
        _floating.IsEnabled = Active.Menu != NavigationMenu.Dock;
        _floating.IsChecked = Active.IsFloating;
        for (var i = 0; i < _rules.Count; i++)
        {
            var row = (Grid)_thresholds.Children[i];
            _fields[i].Menu.SelectedItem = _rules[i].Menu;
            row.Background = i == ActiveIndex ? Brush.Parse("#EEEBFF") : Brushes.Transparent;
        }

        for (var i = 0; i < Presets.Length; i++)
        {
            var selected = Presets[i] == Active.Menu;
            _choices[i].BorderBrush = Brush.Parse(selected ? "#5037EB" : "#DADDEA");
            _choices[i].Background = Brush.Parse(selected ? "#EEEBFF" : "#FFFFFF");
        }

        _updating = false;
    }
}
