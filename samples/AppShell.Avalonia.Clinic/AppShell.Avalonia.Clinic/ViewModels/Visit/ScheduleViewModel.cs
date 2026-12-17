namespace AppShell.Avalonia.Clinic.ViewModels.Visit;

using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Simulation;
using CommunityToolkit.Mvvm.Input;

public sealed partial class ScheduleViewModel : ViewModelBase
{
    private const string ProgressFormat = "Завершено {0} из {1}";
    private readonly MainViewModel _desk;
    private readonly ClinicStore _clinic;
    private DateOnly _date = DemoCalendar.Today;

    public ScheduleViewModel(MainViewModel desk, ClinicStore clinic)
    {
        _desk = desk;
        _clinic = clinic;
    }

    public IReadOnlyList<DayItem> Days { get; private set; } = [];
    public IReadOnlyList<AppointmentItem> Slots { get; private set; } = [];
    public string Month => DemoCalendar.Culture.TextInfo.ToTitleCase(_date.ToString("MMMM yyyy", DemoCalendar.Culture));
    public string Progress => string.Format(ProgressFormat, Slots.Count(slot => slot.Done), Slots.Count);
    public bool Empty => Slots.Count == 0;

    public void Refresh()
    {
        var monday = _date.AddDays(-(((int)_date.DayOfWeek + 6) % 7));
        Days = Enumerable.Range(0, 7).Select(day => new DayItem(monday.AddDays(day), _date)).ToArray();
        Slots = _clinic.Schedule(_desk.Role, _date)
            .Select(booking => new AppointmentItem(booking, _desk.PatientId)).ToArray();
        OnPropertyChanged(string.Empty);
    }

    [RelayCommand]
    private void Choose(DateOnly date)
    {
        _date = date;
        Refresh();
    }

    [RelayCommand]
    private void Previous() => Choose(_date.AddDays(-7));

    [RelayCommand]
    private void Next() => Choose(_date.AddDays(7));

    [RelayCommand]
    private void Today() => Choose(DemoCalendar.Today);
}
