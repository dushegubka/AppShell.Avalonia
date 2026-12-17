namespace AppShell.Avalonia.Clinic.Presentation;

using global::Avalonia.Platform.Storage;
using global::AppShell.Avalonia.Clinic.Records;

public sealed class DocumentExport : IExport
{
    private const string ExportTitle = "Сохранить учебную копию";
    private const string FileName = "clinic-demo.pdf";
    private readonly IStorageProvider _storage;

    public DocumentExport(IStorageProvider storage)
    {
        _storage = storage;
    }

    public async Task<bool> SaveAsync(Patient person, Entry document, CancellationToken token)
    {
        var file = await _storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = ExportTitle, SuggestedFileName = FileName, DefaultExtension = "pdf",
            FileTypeChoices = [new FilePickerFileType("PDF") { Patterns = ["*.pdf"], MimeTypes = ["application/pdf"] }]
        });
        if (file is null)
        {
            return false;
        }

        using (file)
        {
            token.ThrowIfCancellationRequested();
            var bytes = await Task.Run(() => DemoPdf.Render(person, document, token), token);
            token.ThrowIfCancellationRequested();
            await using var target = await file.OpenWriteAsync();
            token.ThrowIfCancellationRequested();
            if (target.CanSeek)
            {
                target.SetLength(0);
            }

            await target.WriteAsync(bytes, token);
        }

        return true;
    }
}
