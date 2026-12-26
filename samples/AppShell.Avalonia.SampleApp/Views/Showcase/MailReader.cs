namespace AppShell.Avalonia.SampleApp.Views.Showcase;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using static global::AppShell.Avalonia.SampleApp.Views.Showcase.ShowcaseUi;

internal sealed class MailReader : Grid
{
    internal MailMessage Message { get; }

    internal MailReader(MailMessage message, Action viewPlan, Action reply)
    {
        Message = message;
        Background = Brushes.White;
        Margin = new Thickness(20, 25, 20, 30);
        RowDefinitions = new RowDefinitions("*,Auto");

        var title = Label(message.Subject, 23, true);
        title.TextWrapping = TextWrapping.Wrap;
        var body = Label(message.Body, 17);
        body.TextWrapping = TextWrapping.Wrap;
        body.LineHeight = 26;

        var details = new StackPanel
        {
            Spacing = 25,
            Children = { title, Sender(message), body }
        };
        if (message.HasPlan)
            details.Children.Add(Attachment(viewPlan));

        Children.Add(new ScrollViewer { Content = details });
        var answer = ActionButton(Row(Icon("M10,5 L3,12 10,19 M4,12 H13 Q21,12 21,20", Brushes.White),
            Label(Pick("Ответить", "Reply"), 15, true, Brushes.White)), reply, true);
        answer.Margin = new Thickness(0, 15, 0, 10);
        Children.Add(answer.Place(row: 1));
    }

    private static Border Sender(MailMessage message)
    {
        var time = Label(message.Time, 13, false, Secondary);
        var name = new StackPanel
        {
            Spacing = 3,
            Children = { Label(message.Sender, 16, true), Label(Pick("кому: мне", "to me"), 14, false, Secondary) }
        };
        return new Border
        {
            Padding = new Thickness(0, 0, 0, 22),
            BorderBrush = Line,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("57,*,Auto"),
                Children = { MailList.Avatar(message, 44), name.Place(1), time.Place(2) }
            }
        };
    }

    private static Button Attachment(Action viewPlan)
    {
        var attachment = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("44,*,Auto"),
            Children =
            {
                Icon("M4,1 H15 L21,7 V23 H4 Z M15,1 V7 H21 M8,18 L12,10 16,17 8,16", Brushes.Red),
                new StackPanel
                {
                    Spacing = 3,
                    Children =
                    {
                        Label(Pick("План.pdf", "Plan.pdf"), 16, true),
                        Label(Pick("162 КБ", "162 KB"), 14, false, Secondary)
                    }
                }.Place(1),
                Icon("M3,12 H21 M14,5 L21,12 14,19").Place(2)
            }
        };
        var button = ActionButton(attachment, viewPlan);
        button.HorizontalAlignment = HorizontalAlignment.Stretch;
        button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        button.BorderBrush = Brush.Parse("#CED1DE");
        button.BorderThickness = new Thickness(1);
        button.Padding = new Thickness(16, 13);
        button.Margin = new Thickness(0, 10, 0, 0);
        ToolTip.SetTip(button, Pick("Открыть план", "Open plan"));
        return button;
    }

    internal static Control Plan(Action back)
    {
        var content = new StackPanel
        {
            Spacing = 20,
            Margin = new Thickness(22),
            Children =
            {
                Label(Pick("План.pdf", "Plan.pdf"), 23, true),
                Label(Pick("Понедельник", "Monday"), 16, true),
                Label(Pick("Планирование задач", "Task planning"), 16),
                Label(Pick("Среда", "Wednesday"), 16, true),
                Label(Pick("Обсуждение прототипа", "Prototype review"), 16),
                Label(Pick("Пятница", "Friday"), 16, true),
                Label(Pick("Проверка сборки и отчёт", "Build verification and report"), 16),
                ActionButton(Label(Pick("К письму", "Back to message")), back)
            }
        };
        return new ScrollViewer { Name = "PlanPage", Content = content };
    }

    internal static Control Reply(MailMessage message, Action sent)
    {
        var editor = new TextBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 120,
            PlaceholderText = Pick("Ваш ответ", "Your reply"),
            Foreground = Ink,
            Background = Brushes.White
        };
        var send = ActionButton(Label(Pick("Отправить", "Send"), 15, true, Brushes.White), sent, true);
        send.IsEnabled = false;
        editor.TextChanged += (_, _) => send.IsEnabled = !string.IsNullOrWhiteSpace(editor.Text);
        var content = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 18,
            Children =
            {
                Label(Pick("Ответ", "Reply"), 22, true),
                Label(Pick("Кому: ", "To: ") + message.Sender, 15),
                Label("Re: " + message.Subject, 16, true),
                editor,
                send
            }
        };
        return new ScrollViewer { Name = "ReplyPage", Content = content };
    }
}
