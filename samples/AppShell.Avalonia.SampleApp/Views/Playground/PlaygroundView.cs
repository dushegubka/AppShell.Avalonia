namespace AppShell.Avalonia.SampleApp.Views.Playground;

using System;
using global::Avalonia.Controls.Primitives;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia.Input.Platform;
using System.Collections.Generic;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::Avalonia.Controls.Shapes;
using global::Avalonia.Styling;
using System.Linq;

public sealed class PlaygroundView : UserControl, IAsyncDisposable
{
    public ValueTask DisposeAsync() => _preview.Host.Session?.DisposeAsync() ?? ValueTask.CompletedTask;

    private readonly PreviewShell _preview;
    private readonly LayoutEditor _editor;
    private readonly List<string> _events = [];

    private static readonly int[] Widths = [320, 390, 540, 640, 768, 960, 1100, 1280, 1440, 1920];
    private readonly ComboBox _width = new() { ItemsSource = Widths, SelectedIndex = 5 };

    private readonly TextBox _text = new()
    {
        IsReadOnly = true, AcceptsReturn = true, FontFamily = new FontFamily("Consolas, monospace"),
        FontSize = 13, Foreground = Brush.Parse("#3927B7"), TextWrapping = TextWrapping.NoWrap
    };

    private readonly Border _sheet = new()
    {
        Background = Brushes.White, BorderThickness = new Thickness(1, 0, 0, 0), BorderBrush = Brush.Parse("#D9DEEB")
    };

    private readonly Button _open = new() { Content = Pick("Меню", "Menu") };

    private readonly Button _close = new()
    {
        Content = Pick("Готово", "Done"), HorizontalAlignment = HorizontalAlignment.Stretch,
        HorizontalContentAlignment = HorizontalAlignment.Center
    };

    private readonly Button _copy = new() { Content = Pick("Копировать", "Copy"), FontSize = 13 };

    private readonly Grid _layout = new()
        { ColumnDefinitions = new ColumnDefinitions("*,0"), Background = Brush.Parse("#F6F8FD") };

    private readonly Grid _main = new() { RowDefinitions = new RowDefinitions("Auto,*,160") };
    private readonly StackPanel _devices = new() { Orientation = Orientation.Horizontal, Spacing = 5 };
    private readonly StackPanel _tabs = new() { Orientation = Orientation.Horizontal, Spacing = 3 };

    private readonly TextBlock _caption = new()
        { VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeight.SemiBold };

    private bool _initialWidth = true;
    private int _tab;
    private bool _compact;
    private bool _ready;

    public PlaygroundView()
    {
        _preview = new PreviewShell(Log);
        _editor = new LayoutEditor(RefreshWidths);
        var frame = new Border
        {
            Background = Brushes.White, BorderBrush = Brush.Parse("#AFB7CD"), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14), ClipToBounds = true, Child = _preview.Host
        };
        var settings = new ScrollViewer { Content = _editor, Margin = new Thickness(16) };
        DockPanel.SetDock(_close, Dock.Bottom);
        _close.Margin = new Thickness(16, 0, 16, 16);
        _sheet.Child = new DockPanel { Children = { _close, settings } };
        _close.Classes.Add("primary");
        _close.Click += (_, _) => Toggle(false);
        _open.Click += (_, _) => Toggle(true);
        var stage = new Viewbox
        {
            Child = frame, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly,
            Margin = new Thickness(18)
        };
        var surface = new Border
        {
            Child = stage,
            Background = new DrawingBrush
            {
                Drawing = new GeometryDrawing
                {
                    Brush = Brush.Parse("#C5CBDF"),
                    Geometry = new EllipseGeometry(new Rect(0, 0, 1.8, 1.8))
                },
                TileMode = TileMode.Tile,
                DestinationRect = new RelativeRect(0, 0, 13, 13, RelativeUnit.Absolute),
                Stretch = Stretch.None
            }
        };
        Grid.SetRow(surface, 1);
        _main.Children.Add(Toolbar());
        _main.Children.Add(surface);
        _main.Children.Add(Output());
        _layout.Children.Add(_main);
        _layout.Children.Add(_sheet);
        Content = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light, Child = _layout };
        SizeChanged += (_, e) => Resize(e.NewSize);
        _width.SelectionChanged += (_, _) => Apply();
        _ready = true;
        Resize(default);
        Apply();
    }

    private Control Toolbar()
    {
        ToolTip.SetTip(_width, Pick("Ширина предпросмотра, DIP", "Preview width, DIP"));
        var reset = new Button { Content = Pick("Сбросить", "Reset") };
        reset.Click += (_, _) =>
        {
            _editor.Reset();
            _preview.Reset();
            _events.Clear();
            _tab = 0;
            RefreshWidths(_compact ? 390 : 960);
        };
        var sizes = new[] { 960, 768, 390 };
        foreach (var size in sizes)
        {
            var device = new Button
            {
                Content = new Rectangle
                {
                    Width = size == 960 ? 20 : size == 768 ? 15 : 10, Height = size == 960 ? 13 : 17,
                    RadiusX = 2, RadiusY = 2, Stroke = Brushes.Black, StrokeThickness = 1.6
                },
                Tag = size, Width = 44, HorizontalContentAlignment = HorizontalAlignment.Center
            };
            ToolTip.SetTip(device,
                size == 960 ? Pick("Компьютер", "Desktop") :
                size == 768 ? Pick("Планшет", "Tablet") : Pick("Телефон", "Phone"));
            device.Click += (_, _) => _width.SelectedItem = size;
            _devices.Children.Add(device);
        }

        var buttons = new WrapPanel
        {
            Children = { _devices, _width, _caption, reset, _open }
        };
        foreach (Control control in buttons.Children)
            control.Margin = new Thickness(3);
        return new Border { Background = Brushes.White, Padding = new Thickness(8, 6), Child = buttons };
    }

    private Control Output()
    {
        foreach (var label in new[] { "XAML", "C#", Pick("События", "Events") })
        {
            var index = _tabs.Children.Count;
            var button = new Button { Content = label, FontSize = 13, Padding = new Thickness(6, 6) };
            button.Click += (_, _) =>
            {
                _tab = index;
                ShowOutput();
            };
            _tabs.Children.Add(button);
        }

        _copy.Padding = new Thickness(6);
        _copy.Click += async (_, _) =>
        {
            try
            {
                var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
                if (clipboard is null)
                {
                    _copy.Content = Pick("Нет доступа", "Unavailable");
                    return;
                }

                await clipboard.SetTextAsync(_text.Text ?? "");
                _copy.Content = Pick("Скопировано", "Copied");
            }
            catch (Exception)
            {
                _copy.Content = Pick("Нет доступа", "Unavailable");
                _text.SelectAll();
            }
        };
        ScrollViewer.SetHorizontalScrollBarVisibility(_text, ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(_text, ScrollBarVisibility.Auto);
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        DockPanel.SetDock(_copy, Dock.Right);
        header.Children.Add(_copy);
        header.Children.Add(_tabs);
        DockPanel.SetDock(header, Dock.Top);
        var panel = new Border
        {
            Background = Brushes.White, Padding = new Thickness(8),
            BorderBrush = Brush.Parse("#D9DEEB"), BorderThickness = new Thickness(0, 1, 0, 0),
            Child = new DockPanel { Children = { header, _text } }
        };
        Grid.SetRow(panel, 2);
        return panel;
    }

    private void Resize(Size size)
    {
        var compact = size.Width < 790;
        if (_initialWidth && size.Width > 0)
        {
            _initialWidth = false;
            if (size.Width < 600)
                _width.SelectedItem = size.Width < 360 ? 320 : 390;
        }

        if (_compact != compact)
        {
            _compact = compact;
            Toggle(!compact);
        }

        _layout.ColumnDefinitions[1].Width = new GridLength(compact ? 0 : 318);
        _devices.IsVisible = size.Width >= 790;
        _caption.IsVisible = size.Width >= 890;
        _open.IsVisible = compact;
        _close.IsVisible = compact;
        _main.RowDefinitions[2].Height = new GridLength(Math.Clamp(size.Height * .27, 126, 220));
        _sheet.MaxHeight = compact ? size.Height * .86 : double.PositiveInfinity;
    }

    private void Toggle(bool visible)
    {
        Grid.SetColumn(_sheet, _compact ? 0 : 1);
        _sheet.VerticalAlignment = _compact ? VerticalAlignment.Bottom : VerticalAlignment.Stretch;
        _sheet.IsVisible = visible;
        _main.IsEnabled = !visible || !_compact;
    }

    private void RefreshWidths(int? previewWidth = null)
    {
        var selected = previewWidth ?? (_width.SelectedItem is int current ? current : 960);
        var widths = Widths.Concat(_editor.Rules.Select(rule => (int)rule.MinWidth))
            .Where(width => width > 0).Distinct().Order().ToArray();
        _ready = false;
        if (_width.ItemsSource is not int[] previous || !previous.SequenceEqual(widths))
            _width.ItemsSource = widths;
        _width.SelectedItem = selected;
        _ready = true;
        Apply();
    }

    private void Apply()
    {
        if (!_ready || _width.SelectedItem is not int width)
            return;
        foreach (Button device in _devices.Children)
        {
            var active = device.Tag is int preset && preset == width;
            device.Classes.Set("primary", active);
            if (device.Content is Rectangle icon)
                icon.Stroke = active ? Brushes.White : Brush.Parse("#393E55");
        }

        _editor.Refresh(width);
        _preview.Host.Width = width;
        _preview.Update(_editor.Rules);
        _preview.Host.Height = width < 600 ? 560 : Math.Max(450, width * .6);
        _caption.Text = $"DIP   ·   {_editor.Active.Menu}";
        var rule = _editor.Active;
        Log(
            $"{width} DIP • {rule.Menu} • {rule.Placement} • {rule.Labels} • {Pick("Плавающее", "Floating")} = {rule.IsFloating}");
        if (_tab != 2)
            ShowOutput();
    }

    private void Log(string message)
    {
        _events.Insert(0, $"{DateTime.Now:HH:mm:ss}   {message}");
        if (_events.Count > 64)
            _events.RemoveAt(64);
        if (_tab == 2)
            ShowOutput();
    }

    private void ShowOutput()
    {
        for (var i = 0; i < _tabs.Children.Count; i++)
            _tabs.Children[i].Classes.Set("primary", i == _tab);
        _copy.Content = Pick("Копировать", "Copy");
        _text.Text = _tab switch
        {
            0 => "<shell:AppShell.NavigationLayouts>\n" + string.Join("\n", _editor.Rules.Select(rule =>
                     $"    <shell:NavigationLayout MinWidth=\"{rule.MinWidth:0}\" Menu=\"{rule.Menu}\"\n        Placement=\"{rule.Placement}\" Labels=\"{rule.Labels}\"\n        GroupDisplay=\"{rule.GroupDisplay}\" IsFloating=\"{rule.IsFloating}\" />")) +
                 "\n</shell:AppShell.NavigationLayouts>",
            1 => "shell.NavigationLayouts.Clear();\n" + string.Join("\n", _editor.Rules.Select(rule =>
                $"shell.NavigationLayouts.Add(new NavigationLayout\n{{\n    MinWidth = {rule.MinWidth:0}, Menu = NavigationMenu.{rule.Menu},\n    Placement = Dock.{rule.Placement}, Labels = NavigationLabels.{rule.Labels},\n    GroupDisplay = GroupDisplay.{rule.GroupDisplay}, IsFloating = {rule.IsFloating.ToString().ToLowerInvariant()}\n}});")),
            _ => string.Join("\n", _events)
        };
    }
}
