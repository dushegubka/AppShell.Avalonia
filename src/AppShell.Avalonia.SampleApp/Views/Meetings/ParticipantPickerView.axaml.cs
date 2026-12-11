namespace AppShell.Avalonia.SampleApp.Views.Meetings;

using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.SampleApp.ViewModels.Meetings;
using global::Avalonia.Controls;
using global::Avalonia.Interactivity;
using Microsoft.Extensions.DependencyInjection;

[AppShellOverlay<ParticipantPickerForm>]
public sealed partial class ParticipantPickerView : UserControl
{
    public ParticipantPickerView()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public ParticipantPickerView(ParticipantPickerForm form) : this()
    {
        DataContext = form;
    }

    private ParticipantPickerForm? Form => DataContext as ParticipantPickerForm;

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
