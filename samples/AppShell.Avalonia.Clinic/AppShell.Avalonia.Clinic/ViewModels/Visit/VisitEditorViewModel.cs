namespace AppShell.Avalonia.Clinic.ViewModels.Visit;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Records;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Clinic.ViewModels.Work;

public sealed partial class VisitEditorViewModel : ViewModelBase
{
    private readonly MainViewModel _desk;
    private readonly ClinicStore _store;
    private VisitDraft _baseline = VisitDraft.Empty;
    private int _id;
    private Role _role;
    private int _revision;

    public VisitEditorViewModel(MainViewModel desk, ClinicStore store)
    {
        _desk = desk;
        _store = store;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Dirty))]
    public partial string Complaint { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Dirty))]
    public partial string Notes { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Dirty))]
    public partial string Conclusion { get; set; } = "";

    [ObservableProperty] public partial bool Conflict { get; private set; }

    public bool Dirty => _baseline != Current();
    private VisitDraft Current() => new(Complaint, Notes, Conclusion);

    public void Load(Role role, int id)
    {
        _id = id;
        _role = role;
        _revision = _store.Version(id);
        _baseline = _store.Draft(role, id);
        Complaint = _baseline.Complaint;
        Notes = _baseline.Notes;
        Conclusion = _baseline.Conclusion;
        Conflict = false;
        OnPropertyChanged(nameof(Dirty));
    }

    public bool Save()
    {
        if (!Dirty)
        {
            return true;
        }

        if (Conflict || _store.Draft(_role, _id) != _baseline || !_store.SaveDraft(_role, _id, Current()))
        {
            Conflict = true;
            return false;
        }

        _baseline = Current();
        OnPropertyChanged(nameof(Dirty));
        return true;
    }

    public void Updated(Change change)
    {
        if (change.PatientId != _id)
        {
            return;
        }

        if (change.Step == Step.Visit)
        {
            if (Dirty)
            {
                Conflict = true;
            }
            else
            {
                Load(_role, _id);
            }
        }
        else
        {
            _revision = _store.Version(_id);
        }
    }

    [RelayCommand]
    private void Keep()
    {
        _desk.Feedback = Save() ? Catalog.Saved : Catalog.StaleDraft;
    }

    [RelayCommand]
    private void Reload() => Load(_role, _id);

    [RelayCommand]
    private async Task SignAsync(CancellationToken token)
    {
        var draft = Current();
        if (!draft.Complete)
        {
            _desk.Feedback = Catalog.DraftIncomplete;
            return;
        }

        if (!Dirty && _store.Draft(_role, _id) != _baseline)
        {
            Conflict = true;
        }

        if (Conflict || !Save())
        {
            _desk.Feedback = Catalog.StaleDraft;
            return;
        }

        await _desk.EditAsync(Step.Visit, token, draft.Document, _revision);
    }
}
