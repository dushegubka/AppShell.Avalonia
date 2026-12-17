namespace AppShell.Avalonia.Clinic.Records;

public sealed record VisitDraft
{
    private const string Format = "Жалобы\n{0}\n\nНаблюдения\n{1}\n\nЗаключение и план\n{2}";

    public VisitDraft(string complaint, string notes, string conclusion)
    {
        Complaint = complaint;
        Notes = notes;
        Conclusion = conclusion;
    }

    public static VisitDraft Empty { get; } = new("", "", "");
    public string Complaint { get; }
    public string Notes { get; }
    public string Conclusion { get; }
    public bool Complete => !string.IsNullOrWhiteSpace(Notes) && !string.IsNullOrWhiteSpace(Conclusion);
    public string Document => string.Format(Format, Complaint.Trim(), Notes.Trim(), Conclusion.Trim());
}
