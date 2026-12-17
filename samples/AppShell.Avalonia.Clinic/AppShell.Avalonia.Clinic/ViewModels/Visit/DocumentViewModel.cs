namespace AppShell.Avalonia.Clinic.ViewModels.Visit;

using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;
using CommunityToolkit.Mvvm.Input;

public sealed partial class DocumentViewModel
{
    private readonly MainViewModel _desk;

    public DocumentViewModel(MainViewModel desk, Entry entry)
    {
        _desk = desk;
        Entry = entry;
        Person = desk.Person!;
    }

    public Entry Entry { get; }
    public Patient Person { get; }
    public bool CanAmend => _desk.Role == Entry.Author;
    public bool CanExport => _desk.Navigation.Exporter is not null;
    public bool Corrected => Entry.Corrects.HasValue;

    [RelayCommand]
    private async Task PinAsync(CancellationToken token)
    {
        _desk.History.Pin(Entry);
        await _desk.Navigation.Chart.GoBackAsync(token);
    }

    [RelayCommand]
    private Task AmendAsync(CancellationToken token) =>
        _desk.PatientId == Entry.PatientId
            ? _desk.EditAsync(Step.Amend, token, reference: Entry.Revision)
            : Task.CompletedTask;

    [RelayCommand]
    private Task CloseAsync(CancellationToken token) => _desk.Navigation.Chart.GoBackAsync(token);

    [RelayCommand]
    private async Task ExportAsync(CancellationToken token)
    {
        if (_desk.Locked || _desk.PatientId != Entry.PatientId || _desk.Navigation.Exporter is not { } target ||
            _desk.Store.ForPrint(_desk.Role, Entry.PatientId, Entry.Revision) is not { } entry)
        {
            return;
        }

        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(token, _desk.Navigation.ExportToken);
        try
        {
            if (await target.SaveAsync(Person, entry, lifetime.Token))
            {
                _desk.Feedback = Work.Catalog.Exported;
            }
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.GetType().Name);
            _desk.Feedback = Work.Catalog.Error;
        }
    }
}
