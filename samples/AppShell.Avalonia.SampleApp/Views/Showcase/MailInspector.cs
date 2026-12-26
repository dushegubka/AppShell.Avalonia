namespace AppShell.Avalonia.SampleApp.Views.Showcase;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using static global::AppShell.Avalonia.SampleApp.Views.Showcase.ShowcaseUi;

internal sealed class MailInspector : Border
{
    private readonly StackPanel _events = new();
    private readonly StackPanel _tree = new();
    private static readonly FontFamily CodeFont = new("Cascadia Mono, Consolas, monospace");

    internal MailInspector(Action close)
    {
        Background = Night;
        Padding = new Thickness(20, 15);
        var heading = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Children =
            {
                Label(Pick("Инспектор", "Inspector"), 21, true, Brushes.White),
                IconButton(Close, Pick("Закрыть инспектор", "Close inspector"), close, Brushes.White).Place(1)
            }
        };
        var body = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*,Auto,*"),
            Children =
            {
                heading,
                new ScrollViewer { Content = _tree, Margin = new Thickness(0, 14) }.Place(row: 1),
                new Border
                {
                    BorderThickness = new Thickness(0, 1),
                    BorderBrush = Brush.Parse("#63697D"),
                    Padding = new Thickness(0, 16),
                    Child = Label(Pick("События", "Events"), 20, true, Brushes.White)
                }.Place(row: 2),
                new ScrollViewer { Content = _events }.Place(row: 3)
            }
        };
        Child = body;
    }

    internal void Update(params string[] levels)
    {
        _tree.Children.Clear();
        for (var index = 0; index < levels.Length; index++)
        {
            var active = index == levels.Length - 1;
            var caption = Label(levels[index], 15, active, Brushes.White);
            caption.FontFamily = CodeFont;
            _tree.Children.Add(new Border
            {
                Margin = new Thickness(index * 19, 0, 0, 2),
                Padding = new Thickness(8, 7),
                Background = active ? Brush.Parse("#3D3969") : null,
                CornerRadius = new CornerRadius(7),
                Child = Row(active ? Label("●", 14, false, Brush.Parse("#968BFF")) : Icon(Down, Brushes.White), caption)
            });
        }
    }

    internal void Record(string operation)
    {
        var time = Label(DateTime.Now.ToString("HH:mm:ss"), 13, false, Brushes.White);
        var name = Label(operation, 14, false, Brushes.White);
        time.FontFamily = name.FontFamily = CodeFont;
        _events.Children.Insert(0, new Border
        {
            Padding = new Thickness(1, 8),
            BorderBrush = Brush.Parse("#505668"),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("83,*"),
                Children = { time, name.Place(1) }
            }
        });
        if (_events.Children.Count > 30)
            _events.Children.RemoveAt(30);
    }
}
