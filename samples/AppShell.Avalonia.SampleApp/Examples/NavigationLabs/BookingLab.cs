namespace AppShell.Avalonia.SampleApp.Examples.NavigationLabs;

using global::Avalonia.Controls;
using Period = (System.DateOnly Start, System.DateOnly End, string Zone);
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class BookingLab : NavigationLab
{
    private readonly TextBlock _confirmed = Note("");
    private DateOnly _date = DateOnly.FromDateTime(DateTime.Today);
    private Period _period;

    internal BookingLab(RecipeId id)
    {
        if (id == RecipeId.Picker)
        {
            _confirmed.Text = Pick("Заезд ·", "Check-in ·") + $" {_date:dd.MM.yyyy}";
            AddSection("booking", Pick("Бронь", "Booking"), Page(Pick("Бронь", "Booking"),
                Note(Pick("Номер 18 · две ночи", "Room 18 · two nights")), _confirmed,
                Note(Pick("Выберите новую дату заезда. После подтверждения эта бронь обновится.",
                    "Choose another check-in date. Applying it updates this booking.")),
                ActionButton(Pick("Выбрать дату", "Choose date"), ChooseDateAsync, true)));
        }
        else
        {
            _period = (_date, _date.AddDays(6), "UTC+03:00");
            _confirmed.Text = PeriodLabel(_period);
            AddSection("reports", Pick("Отчёты", "Reports"), Page(Pick("Отчёты", "Reports"), _confirmed,
                Note(Pick("Попробуйте поставить конец раньше начала. Исправьте даты и выберите часовой пояс.",
                    "Try an end date before the start. Then correct the dates and choose a time zone.")),
                ActionButton(Pick("Изменить период", "Change period"), ChoosePeriodAsync, true)));
        }

        Status.Text = Pick("Подтвердите выбор или вернитесь назад, чтобы оставить прежнее значение.",
            "Apply your selection or go back to keep the previous value.");
    }

    private async Task ChooseDateAsync()
    {
        var result = await Nav.PushForResultAsync<DateOnly, DateOnly>(_date, context =>
        {
            var date = new DatePicker { SelectedDate = AsLocalDate(context.Input) };
            return new ShellPageContent(Page(Pick("Дата заезда", "Check-in date"),
                Note(Pick("Сейчас в брони · ", "Current booking · ") + context.Input.ToString("dd.MM.yyyy")), date,
                ActionButton(Pick("Применить", "Apply"), () => context.CompleteAsync(ReadDate(date)), true), Back()));
        });

        if (result is ShellPageResult<DateOnly>.Completed selected)
        {
            _date = selected.Value;
            _confirmed.Text = Pick("Заезд ·", "Check-in ·") + $" {_date:dd.MM.yyyy}";
            Status.Text = Pick("Дата бронирования обновлена.", "Booking date updated.");
        }
        else
            Status.Text = Pick("Дата бронирования сохранена без изменений.", "Booking date unchanged.");
    }

    private async Task ChoosePeriodAsync()
    {
        var result = await Nav.PushForResultAsync<Period, Period>(
            _period, context =>
            {
                var start = new DatePicker { SelectedDate = AsLocalDate(context.Input.Start) };
                var end = new DatePicker { SelectedDate = AsLocalDate(context.Input.End) };
                var zone = new ComboBox
                {
                    ItemsSource = new[] { "UTC", "UTC+03:00", "UTC+05:00", "UTC+08:00" },
                    SelectedItem = context.Input.Zone
                };
                var apply = ActionButton(Pick("Применить", "Apply"),
                    () => context.CompleteAsync((ReadDate(start), ReadDate(end), (string)zone.SelectedItem!)), true);

                void Validate()
                {
                    apply.IsEnabled = start.SelectedDate <= end.SelectedDate;
                    Status.Text = apply.IsEnabled
                        ? Pick("Выберите границы периода.", "Choose the start and end dates.")
                        : Pick("Конец периода раньше начала.", "The end date precedes the start date.");
                }

                start.SelectedDateChanged += (_, _) => Validate();
                end.SelectedDateChanged += (_, _) => Validate();
                Validate();
                return new ShellPageContent(Page(Pick("Период", "Period"), Note(Pick("С", "From")), start,
                    Note(Pick("По", "To")), end,
                    Note(Pick("Часовой пояс", "Time zone")), zone, apply, Back()));
            });

        if (result is ShellPageResult<Period>.Completed selected)
        {
            _period = selected.Value;
            _confirmed.Text = PeriodLabel(_period);
            Status.Text = Pick("Даты и часовой пояс обновлены.", "Dates and time zone updated.");
        }
        else
            Status.Text = Pick("Прежний период сохранён.", "Previous period retained.");
    }

    private static DateTimeOffset AsLocalDate(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue));
    private static DateOnly ReadDate(DatePicker picker) => DateOnly.FromDateTime(picker.SelectedDate!.Value.Date);

    private static string PeriodLabel(Period period) =>
        $"{period.Start:dd.MM.yyyy} — {period.End:dd.MM.yyyy} · {period.Zone}";
}
