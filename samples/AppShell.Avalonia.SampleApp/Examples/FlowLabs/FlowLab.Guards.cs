namespace AppShell.Avalonia.SampleApp.Examples.FlowLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed partial class FlowLab
{
    private ContentPage Workspace(string company) =>
        Screen(Pick($"Компания {company}", $"Company {company}"),
            Pick("Попробуйте сменить компанию в редакторе.", "Try changing the company from the editor."),
            ActionButton(Pick("Открыть документ", "Open document"), () => EditCompany(company)));

    private Task<NavigationResult> EditCompany(string company)
    {
        var next = company == "A" ? "B" : "A";
        var permission = new CheckBox { Content = Pick("Разрешить уход", "Allow leaving"), IsChecked = false };
        var editor = Screen(Pick("Редактор компании", "Company editor"),
            Pick($"Компания {company} · документ № 17", $"Company {company} · document #17"), permission,
            ActionButton(Pick($"Перейти в {next}", $"Switch to {next}"), async () =>
            {
                var result = await Restart(Workspace(next));
                _status.Text = result == NavigationResult.Completed
                    ? Pick($"Выбрана компания {next}", $"Selected company {next}")
                    : Pick($"Переход отклонён. Выбрана {company}", $"Switch rejected. Still in {company}");
            }));
        return Nav.PushAsync(new ShellPageContent(editor,
            CanLeaveAsync: _ => ValueTask.FromResult(permission.IsChecked == true)));
    }

    private ContentPage Contracts() => Screen(Pick("Договоры", "Contracts"),
        Pick("Откройте редактор, затем перейдите к просмотру.", "Open the editor and then the preview."),
        ActionButton(Pick("Редактировать", "Edit"), OpenEditor));

    private Task<NavigationResult> OpenEditor()
    {
        var blocked = false;
        var body = new TextBox { Text = Pick("Доставка до 15 мая", "Delivery by 15 May") };
        var editor = Screen(Pick("Договор № 17", "Contract #17"),
            Pick("Измените текст и откройте просмотр.", "Edit the text and open the preview."), body,
            ActionButton(Pick("Предпросмотр", "Preview"), async () =>
            {
                var conflict = new CheckBox { Content = Pick("Конфликт сохранения", "Save conflict") };
                conflict.IsCheckedChanged += (_, _) => blocked = conflict.IsChecked == true;
                var preview = Screen(Pick("Предпросмотр", "Preview"), body.Text ?? string.Empty, conflict,
                    ActionButton(Pick("Открыть договор № 18", "Open contract #18"), async () =>
                    {
                        var result = await Restart(Screen(Pick("Договор № 18", "Contract #18"),
                            Pick("История прежнего документа очищена.", "Previous contract history cleared."),
                            ActionButton(Pick("К договорам", "Contracts"), () => Restart(Contracts()))));
                        _status.Text = result == NavigationResult.Rejected
                            ? Pick("Скрытый редактор запретил замену. Снимите флажок для повтора.",
                                "The hidden editor blocked replacement. Clear the checkbox to retry.")
                            : Pick("Открыт новый документ", "New contract opened");
                    }));
                if (await Push(preview) == NavigationResult.Completed)
                {
                    conflict.IsChecked = true;
                }
            }));
        return Nav.PushAsync(new ShellPageContent(editor, CanLeaveAsync: _ => ValueTask.FromResult(!blocked)));
    }

    private ContentPage Reports() => Screen(Pick("Сводка", "Summary"),
        Pick("Выберите момент сбоя загрузки отчёта.", "Choose when the report should fail."),
        ActionButton(Pick("До замены", "Before replacement"), () => LoadReport(true)),
        ActionButton(Pick("В NavigatedTo", "In NavigatedTo"), () => LoadReport(false), false));

    private async Task LoadReport(bool beforeCommit)
    {
        var report = Screen(Pick("Отчёт за май", "May report"),
            Pick("Не удалось загрузить данные.", "Unable to load data."));
        var failure = new FormatException(Pick("Ошибка формата отчёта", "Report format error"));
        if (!beforeCommit)
        {
            report.NavigatedTo += (_, _) => throw failure;
        }

        try
        {
            if (beforeCommit)
            {
                await Nav.ReplaceStackAsync(new ShellPageRequest(_ => throw failure));
                return;
            }

            await Restart(report);
        }
        catch (FormatException error) when (ReferenceEquals(error, failure))
        {
            if (!ReferenceEquals(report, _section.CurrentPage))
            {
                _status.Text = Pick("Корень прежний. Повторите переход.", "The root is unchanged. Retry navigation.");
                return;
            }

            _status.Text = Pick("Отчёт уже открыт. Повторите только загрузку.",
                "Report already open. Retry loading only.");
            report.Content = ActionButton(Pick("Загрузить ещё раз", "Retry loading"), () =>
            {
                report.Content = new StackPanel
                {
                    Spacing = 12,
                    Children =
                    {
                        Note(Pick("Отчёт за май · 126 заказов", "May report · 126 orders")),
                        ActionButton(Pick("К сводке", "Summary"), () => Restart(Reports()))
                    }
                };
                _status.Text = Pick("Данные загружены на той же странице.", "Data loaded on the same page.");
                return Task.CompletedTask;
            });
        }
    }
}
