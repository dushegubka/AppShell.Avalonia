namespace AppShell.Avalonia.SampleApp.Views.Meetings;

using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Overlays.Registration;
using global::AppShell.Avalonia.SampleApp.ViewModels.Meetings;

[AppShellOverlay<ParticipantPickerViewModel>]
public sealed partial class ParticipantPickerView : UserControl
{
    public ParticipantPickerView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public ParticipantPickerView(ParticipantPickerViewModel form) : this()
    {
        DataContext = form;
    }

    private ParticipantPickerViewModel? Form => DataContext as ParticipantPickerViewModel;

    private async void LoadParticipants(object? sender, RoutedEventArgs args)
    {
        if (Form is { } form)
        {
            await form.LoadAsync();
        }
    }

    private void ApplyParticipants(object? sender, RoutedEventArgs args) => Form?.Apply();
    private void CancelSelection(object? sender, RoutedEventArgs args) => Form?.Cancel();
}
