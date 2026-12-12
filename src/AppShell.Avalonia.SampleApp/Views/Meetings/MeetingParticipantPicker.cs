namespace AppShell.Avalonia.SampleApp.Views.Meetings;

using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.SampleApp.Services.Meetings;
using global::AppShell.Avalonia.SampleApp.ViewModels.Meetings;

public sealed class MeetingParticipantPicker : IMeetingParticipantPicker
{
    private readonly OverlayContext<MeetingDraft, MeetingDraft> _context;

    public MeetingParticipantPicker(OverlayContext<MeetingDraft, MeetingDraft> context)
    {
        _context = context;
    }

    internal ParentModalVisibility ParentVisibility { get; set; } = ParentModalVisibility.Hide;

    public async Task<Participant[]?> PickAsync(Participant[] currentParticipants)
    {
        var result = await _context.ShowChildAsync(
            AppShellOverlays.ParticipantPicker, currentParticipants, ModalPresentation.Dialog, ParentVisibility);
        return result is OverlayResult<Participant[]>.Completed selected ? selected.Value : null;
    }
}
