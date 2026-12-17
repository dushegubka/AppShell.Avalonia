namespace AppShell.Avalonia.Clinic.Simulation;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;

internal static class Archive
{
    private const string Visit =
        "Плановая консультация. Обсудили режим дня и самочувствие. Согласован повторный визит.";

    private const string Session = "Индивидуальная встреча. Отмечает более устойчивый распорядок дня.";
    private const string Assessment = "Обследование завершено. Контакт установлен. Результаты переданы лечащему врачу.";
    private const string Decision = "Комиссия рассмотрела материалы. Продолжить консультативную помощь.";
    private const string Referral = "Оценка динамики самочувствия. Подготовить заключение для следующего приёма.";
    private const string Therapy = "Выполнены задачи индивидуальной программы за период.";
    public const int Documents = 50;
    public const int Visits = 20;
    public const int Reviews = Patients.Count / 2;

    public static IEnumerable<Entry> Generate(Patient patient)
    {
        if (patient.Id > Patients.Count)
        {
            yield break;
        }

        for (var i = 0; i < Documents; i++)
        {
            var (step, role, text) = (i % 5) switch
            {
                0 or 3 => (Step.Visit, patient.Child ? Role.Child : Role.Psychiatrist, Visit),
                1 => (Step.Assess, Role.Psychologist, Assessment),
                2 => (Step.Refer, patient.Child ? Role.Child : Role.Psychiatrist, Referral),
                _ when i == 4 && patient.Id % 2 == 0 => (Step.Decline, Role.Commission, Decision),
                _ when i % 2 == 0 => (Step.Support, Role.Social, Therapy),
                _ => (Step.Therapy, Role.Therapist, Session)
            };
            var ageDays = DemoCalendar.Today.DayNumber - patient.Birth.DayNumber;
            var days = Math.Min(7 + (i < 5 ? i * 13 : 65 + (i - 5) * 78 + (int)(Math.Sin(i * 0.53) * 98)) +
                                patient.Id % 6, Math.Max(1, ageDays - 2));
            yield return new Entry
            {
                PatientId = patient.Id, Revision = -1 - i, Author = role, Text = text, Kind = step,
                At = DemoCalendar.Today.AddDays(-days).ToDateTime(new TimeOnly(9 + i % 7, 10 + i % 4 * 10))
            };
        }
    }
}
