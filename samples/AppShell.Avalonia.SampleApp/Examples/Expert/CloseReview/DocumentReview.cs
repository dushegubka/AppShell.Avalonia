namespace AppShell.Avalonia.SampleApp.Examples.Expert.CloseReview;

using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.SampleApp.Examples.WindowLabs;
using static global::AppShell.Avalonia.SampleApp.Examples.WindowLabs.LabPane;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class DocumentReview
{
    private readonly AppShellSession _session;
    private readonly Dictionary<string, TextBox> _drafts = [];
    private bool _reviewing;

    internal DocumentReview(LabPane pane)
    {
        _session = pane.Session;
        pane.Body.Children.Add(Label(Pick("Закройте окно, чтобы проверить изменения во всех документах.",
            "Close this window to review changes across all documents.")));
        var names = new[]
        {
            Pick("Смета", "Estimate"), Pick("Договор", "Contract"), Pick("План работ", "Work plan"),
            Pick("Заявка", "Request"), Pick("Список поставщиков", "Suppliers"), Pick("Счёт", "Invoice"),
            Pick("Доставка", "Delivery"), Pick("Отчёт", "Report"), Pick("Письмо", "Letter"), Pick("Акт", "Receipt")
        };
        for (var index = 0; index < names.Length; index++)
        {
            var number = (index + 1).ToString("D2");
            var input = new TextBox { Text = names[index], MinWidth = 0 };
            global::Avalonia.Automation.AutomationProperties.SetName(input,
                Pick($"Документ {number}", $"Document {number}"));
            _drafts.Add(number, input);
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 10 };
            row.Children.Add(new TextBlock { Text = number, VerticalAlignment = VerticalAlignment.Center });
            Grid.SetColumn(input, 1);
            row.Children.Add(input);
            pane.Body.Children.Add(row);
        }
    }

    internal Dictionary<string, string> Saved { get; } = [];

    internal async Task<bool> CanCloseAsync()
    {
        if (_reviewing) return false;
        _reviewing = true;
        try
        {
            var result = await _session.Dialogs.ShowAsync<string, bool>(
                Pick("Сохранить изменения?", "Save changes?"), Review);
            return result is OverlayResult<bool>.Completed(true);
        }
        finally
        {
            _reviewing = false;
        }
    }

    private Control Review(OverlayContext<string, bool> context)
    {
        var selection = new Dictionary<string, CheckBox>();
        var body = new StackPanel { Spacing = 6 };
        var error = Label("");
        error.IsVisible = false;
        var simulate = new CheckBox { Content = Pick("Ошибка записи", "Simulate write failure") };
        var save = new Button { Content = Pick("Сохранить и выйти", "Save and exit") };
        save.Classes.Add("primary");
        body.Children.Add(Guide(context.Input));
        body.Children.Add(Label(Pick("При выходе правки без отметки будут потеряны.",
            "Unselected changes will be discarded on exit.")));
        body.Children.Add(ActionButton(Pick("Снять все", "Clear selection"), () =>
        {
            foreach (var choice in selection.Values) choice.IsChecked = false;
        }));
        var list = new StackPanel { Spacing = 2 };
        foreach (var (number, input) in _drafts)
        {
            var check = new CheckBox { Content = number, IsChecked = true };
            selection.Add(number, check);
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 8 };
            var caption = Label(input.Text ?? "");
            caption.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(caption, 1);
            row.Children.Add(check);
            row.Children.Add(caption);
            list.Children.Add(row);
        }

        body.Children.Add(new ScrollViewer { MaxHeight = 208, Content = list });
        body.Children.Add(simulate);
        body.Children.Add(error);
        body.Children.Add(save);
        body.Children.Add(ActionButton(Pick("Отмена", "Cancel"), context.Cancel));
        save.Click += (_, _) =>
        {
            var selected = selection.Where(pair => pair.Value.IsChecked == true).Select(pair => pair.Key).ToList();
            if (selected.Count > 0 && simulate.IsChecked == true)
            {
                simulate.IsChecked = false;
                error.Text = Pick("Не удалось записать документы. Повторите попытку.",
                    "Could not write documents. Your selection is intact.");
                error.IsVisible = true;
                save.Content = Pick("Повторить", "Retry");
                return;
            }

            foreach (var number in selected) Saved[number] = _drafts[number].Text ?? "";
            context.Complete(true);
        };
        return new ScrollViewer { Content = body, MaxHeight = 540, MaxWidth = 340 };
    }
}
