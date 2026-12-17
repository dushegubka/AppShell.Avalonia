namespace AppShell.Avalonia.Clinic.Presentation;

using global::AppShell.Avalonia.Clinic.Records;

public interface IExport
{
    Task<bool> SaveAsync(Patient person, Entry document, CancellationToken token);
}
