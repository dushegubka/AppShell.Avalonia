namespace AppShell.Avalonia.SampleApp.Views.Meetings;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.SampleApp.ViewModels.Meetings;

[AppShellOverlay<MeetingViewModel>]
public sealed partial class MeetingView : UserControl
{
    private readonly MeetingParticipantPicker? _participantPicker;

    public MeetingView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public MeetingView(MeetingViewModel form, MeetingParticipantPicker participantPicker) : this()
    {
        _participantPicker = participantPicker;
        DataContext = form;
        UpdatePickerVisibility();
    }

    private async void PickParticipants(object? sender, RoutedEventArgs args)
    {
        if (DataContext is MeetingViewModel form)
        {
            await form.PickParticipantsAsync();
        }
    }

    private void ChangePickerVisibility(object? sender, RoutedEventArgs args) => UpdatePickerVisibility();

    private void UpdatePickerVisibility()
    {
        if (_participantPicker is { } picker)
        {
            picker.ParentVisibility = KeepMeetingVisible.IsChecked == true
                ? ParentModalVisibility.KeepVisible
                : ParentModalVisibility.Hide;
        }
    }
}
