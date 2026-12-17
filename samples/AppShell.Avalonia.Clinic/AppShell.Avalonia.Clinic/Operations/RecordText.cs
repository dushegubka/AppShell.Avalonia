namespace AppShell.Avalonia.Clinic.Operations;

internal static class RecordText
{
    private const string Appointment = "{0:dd.MM.yyyy}  {1:HH:mm} · {2}";
    private const string Classification = "Д-{0} · {1}";
    private const string Bed = "Место № {0} · {1}";
    private const string Area = "Участок {0:00} · {1}";
    private const string Version = "Дополнение к записи № {0} · {1}";

    public static string Format(Request request)
    {
        var text = request.Note.Trim();
        return request.Step switch
        {
            Step.Book or Step.Reschedule => string.Format(Appointment, request.Date, request.Time, text),
            Step.Classify => string.Format(Classification, (int)request.Group, text),
            Step.Admit => string.Format(Bed, request.Number, text),
            Step.Transfer => string.Format(Area, request.Number, text),
            Step.Amend => string.Format(Version, request.Number, text),
            _ => text
        };
    }
}
