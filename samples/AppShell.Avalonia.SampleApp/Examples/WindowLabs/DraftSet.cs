namespace AppShell.Avalonia.SampleApp.Examples.WindowLabs;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Session;
using static LabPane;

internal sealed class DraftSet
{
    private readonly HashSet<string> _dirty = [];
    private readonly TextBlock _count = Label("");

    private readonly CheckBox _simulate = new()
        { Content = Pick("Правка во время вопроса", "Edit during confirmation") };

    private readonly TextBlock _feedback = Label("");
    private readonly TextBox _first;
    private readonly AppShellSession _session;
    private long _revision;
    private bool _asking;

    internal DraftSet(LabPane pane)
    {
        _session = pane.Session;
        pane.Body.Children.Add(Guide(Pick(
            "Сохраните один документ и нажмите «Закрыть B». Для оставшихся документов появится общий вопрос.",
            "Save one draft and choose Close B. You will be asked once about the remaining drafts.")));
        pane.Body.Children.Add(_count);
        pane.Body.Children.Add(_feedback);
        _first = AddDraft(pane.Body, Pick("Смета", "Estimate"), Pick("Раздел 2", "Section 2"));
        AddDraft(pane.Body, Pick("Договор", "Contract"), Pick("Проверить даты", "Check dates"));
        AddDraft(pane.Body, Pick("Акт", "Receipt"), Pick("Поставка", "Delivery"));
        pane.Body.Children.Add(_simulate);
    }

    private TextBox AddDraft(StackPanel body, string name, string text)
    {
        var input = new TextBox { Text = text };
        global::Avalonia.Automation.AutomationProperties.SetName(input, name);
        var saved = "";
        var save = new Button { Content = Pick("Сохранить", "Save") };
        save.Click += (_, _) =>
        {
            saved = input.Text ?? "";
            Update();
        };

        void Update()
        {
            _revision++;
            _feedback.Text = "";
            if (saved == input.Text)
            {
                _dirty.Remove(name);
            }
            else
            {
                _dirty.Add(name);
            }

            save.IsEnabled = _dirty.Contains(name);
            _count.Text = Pick($"Несохранённых документов: {_dirty.Count} из 3",
                $"Unsaved documents: {_dirty.Count} of 3");
        }

        input.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBox.TextProperty) Update();
        };
        Update();
        body.Children.Add(Label(name));
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 6 };
        Grid.SetColumn(save, 1);
        row.Children.Add(input);
        row.Children.Add(save);
        body.Children.Add(row);
        return input;
    }

    internal async Task<bool> CanCloseAsync()
    {
        if (_asking) return false;
        if (_dirty.Count == 0) return true;

        _asking = true;
        var revision = _revision;
        try
        {
            var answer = _session.Dialogs.ConfirmAsync(Pick($"Отбросить изменения во всех документах ({_dirty.Count})?",
                $"Discard changes in all modified documents ({_dirty.Count})?"));
            if (_simulate.IsChecked == true)
            {
                _simulate.IsChecked = false;
                _first.Text += " +";
            }

            var confirmed = await answer;
            if (revision != _revision)
            {
                _feedback.Text = Pick("Смета изменилась. Подтвердите закрытие заново.",
                    "The estimate changed. Confirm again to close.");
                return false;
            }

            _feedback.Text = confirmed ? "" : Pick("Закрытие отменено.", "Close cancelled.");
            return confirmed;
        }
        finally
        {
            _asking = false;
        }
    }
}
