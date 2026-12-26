namespace AppShell.Avalonia.SampleApp.Views.Showcase;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using static global::AppShell.Avalonia.SampleApp.Views.Showcase.ShowcaseUi;

internal sealed class MailList : Grid
{
    private readonly Dictionary<MailMessage, Button> _rows = new();
    private readonly TextBlock _empty = Label(Pick("Писем не найдено", "No messages found"), 15, false, Secondary);

    internal MailMessage[] Messages { get; } = MailMessage.CreateInbox();

    internal MailList(Action<MailMessage> open)
    {
        Background = Brushes.White;
        RowDefinitions = new RowDefinitions("Auto,*");
        var search = new TextBox
        {
            PlaceholderText = Pick("Поиск писем", "Search mail"),
            VerticalContentAlignment = VerticalAlignment.Center,
            MinHeight = 42,
            CornerRadius = new CornerRadius(8),
            BorderBrush = Brush.Parse("#CED1DE"),
            Background = Brushes.White,
            Foreground = Ink,
            InnerLeftContent = Icon("M18,10 A8,8 0 1 1 2,10 A8,8 0 1 1 18,10 M16,16 L22,22", Secondary)
        };
        search.TextChanged += (_, _) => Filter(search.Text?.Trim() ?? string.Empty);
        Children.Add(new StackPanel
        {
            Margin = new Thickness(15, 17, 15, 21),
            Spacing = 18,
            Children = { Label(Pick("Входящие", "Inbox"), 21, true), search }
        });

        var list = new StackPanel();
        foreach (var message in Messages)
        {
            var button = ActionButton(Summary(message), () => open(message));
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            button.BorderBrush = Line;
            button.BorderThickness = new Thickness(3, 0, 0, 1);
            button.CornerRadius = new CornerRadius(0);
            button.Padding = new Thickness(13, 16, 13, 16);
            list.Children.Add(button);
            _rows.Add(message, button);
        }

        _empty.IsVisible = false;
        _empty.Margin = new Thickness(16);
        list.Children.Add(_empty);
        Children.Add(new ScrollViewer { Content = list }.Place(row: 1));
    }

    internal void Highlight(MailMessage? selection)
    {
        foreach (var (message, button) in _rows)
        {
            var selected = message == selection;
            button.Background = selected ? Brush.Parse("#EDEBFF") : Brushes.Transparent;
            button.BorderBrush = selected ? Accent : Line;
            button.BorderThickness = selected ? new Thickness(3, 0, 0, 0) : new Thickness(0, 0, 0, 1);
            button.Padding = selected ? new Thickness(13, 16, 13, 17) : new Thickness(16, 16, 13, 16);
        }
    }

    private void Filter(string query)
    {
        foreach (var (message, button) in _rows)
            button.IsVisible = message.Sender.Contains(query, StringComparison.OrdinalIgnoreCase)
                               || message.Subject.Contains(query, StringComparison.OrdinalIgnoreCase)
                               || message.Body.Contains(query, StringComparison.OrdinalIgnoreCase);
        _empty.IsVisible = !_rows.Values.Any(button => button.IsVisible);
    }

    internal static Border Avatar(MailMessage message, int diameter = 42)
    {
        var active = message.HasPlan;
        var initial = Label(message.FirstName[..1], 19, false, active ? Brushes.White : Ink);
        initial.HorizontalAlignment = HorizontalAlignment.Center;
        return new Border
        {
            Width = diameter,
            Height = diameter,
            CornerRadius = new CornerRadius(diameter / 2.0),
            VerticalAlignment = VerticalAlignment.Top,
            Child = initial,
            Background = Brush.Parse(active ? "#958DFB" : "#E8EAF3")
        };
    }

    private static Grid Summary(MailMessage message)
    {
        var sender = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Children = { Label(message.FirstName, 16, true), Label(message.Time, 13, false, Secondary).Place(1) }
        };
        var detail = new StackPanel
        {
            Spacing = 3,
            Children =
            {
                sender,
                Label(message.Subject, 14, true),
                Label(message.Body.Replace('\n', ' '), 14, false, Secondary)
            }
        };
        return new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("54,*"),
            Children = { Avatar(message), detail.Place(1) }
        };
    }
}
