namespace AppShell.Avalonia.SampleApp.Views.Meetings;

using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.SampleApp.ViewModels.Meetings;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using Microsoft.Extensions.DependencyInjection;

[AppShellOverlay<MeetingForm>]
public sealed partial class MeetingView : UserControl
{
    public MeetingView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public MeetingView(MeetingForm form) : this()
    {
        DataContext = form;
    }

    private MeetingForm? Form => DataContext as MeetingForm;

    private async void PickParticipants(object? sender, RoutedEventArgs args)
    {
        if (Form is { } form)
        {
            await form.PickParticipantsAsync();
        }
    }

    private void SaveMeeting(object? sender, RoutedEventArgs args) => Form?.Save();
    private void CancelMeeting(object? sender, RoutedEventArgs args) => Form?.Cancel();
}
