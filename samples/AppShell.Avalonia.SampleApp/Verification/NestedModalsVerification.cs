namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.SampleApp.ViewModels.Meetings;
using global::AppShell.Avalonia.SampleApp.Views;
using global::AppShell.Avalonia.SampleApp.Views.Meetings;

internal static class NestedModalsVerification
{
    private const string NestedMeetingTitle = "Planning the release";

    private const string ParticipantName = "Anna Smirnova";

    private const string NestedMeetingError = "The generated meeting form did not open or retain its title.";

    private const string NestedPickerError = "The nested picker did not load users from its registered directory.";

    private const string HiddenParentError = "The picker should be the only visible form in the default mode.";

    private const string VisibleParentError = "The parent form should remain visible with input disabled.";

    private const string NestedBackError = "Back did not return to the same meeting without applying the selection.";

    private const string NestedApplyError = "Applying the selection did not update the original meeting.";

    private const string NestedSaveError = "The meeting did not return its saved title.";

    private const string MeetingPickerContractError =
        "The meeting did not apply the selection returned by its picker service.";

    private const string MeetingSaveBindingError = "The meeting save button must bind to the ViewModel command.";

    internal static void VerifyNestedMeeting(MainWindow window)
    {
        var host = window.OverlayHost;
        VerifyMeetingPickerContract(window.Session);
        OverlaysVerification.Activate(NavigationVerification.VisibleButton(window, "New meeting"));
        SampleVerification.WaitUntil(() => host.Dialog?.Content is MeetingView view && view.IsAttachedToVisualTree(),
            NestedMeetingError);
        var parent = (MeetingView)host.Dialog!.Content;
        var viewModel = (MeetingViewModel)parent.DataContext!;
        var title = parent.GetVisualDescendants().OfType<TextBox>()
            .Single(control => control.Name == "MeetingTitleInput");
        OverlaysVerification.EnterName(title, NestedMeetingTitle);

        OpenPicker();
        SampleVerification.Require(host.ParentDialog is null && !parent.IsAttachedToVisualTree(), HiddenParentError);
        SampleVerification.Require(
            SampleVerification.Complete(window.Session.Navigation.GoBackAsync()) == NavigationResult.Completed,
            NestedBackError);
        WaitForParent();
        SampleVerification.Require(viewModel.Participants.Count == 0, NestedBackError);

        var keepParent = parent.GetVisualDescendants().OfType<CheckBox>()
            .Single(control => control.Name == "KeepMeetingVisible");
        keepParent.IsChecked = true;
        var picker = OpenPicker();
        SampleVerification.Require(ReferenceEquals(host.ParentDialog?.Content, parent) && parent.IsEffectivelyVisible &&
                                   !parent.IsEffectivelyEnabled, VisibleParentError);
        var participant = picker.GetVisualDescendants().OfType<CheckBox>()
            .Single(control => Equals(control.Content, ParticipantName));
        participant.IsChecked = true;
        var apply = picker.GetVisualDescendants().OfType<Button>()
            .Single(control => control.Name == "ApplyParticipantsButton");
        OverlaysVerification.Activate(apply);

        WaitForParent();
        SampleVerification.WaitUntil(
            () => viewModel.Participants.Count == 1 && viewModel.Participants[0].Name == ParticipantName, NestedApplyError);

        var save = NavigationVerification.VisibleButton(window, "Save meeting");
        SampleVerification.Require(save.Command is not null, MeetingSaveBindingError);
        OverlaysVerification.Activate(save);
        SampleVerification.WaitUntil(() => !host.HasModal && window.GetVisualDescendants().OfType<TextBlock>()
                .Any(control => control.Name == "SavedMeetingStatus" && control.Text == NestedMeetingTitle),
            NestedSaveError);

        ParticipantPickerView OpenPicker()
        {
            var choose = parent.GetVisualDescendants().OfType<Button>()
                .Single(control => control.Name == "PickParticipantsButton");
            OverlaysVerification.Activate(choose);
            SampleVerification.WaitUntil(() =>
            {
                window.UpdateLayout();
                return host.Dialog?.Content is ParticipantPickerView view && view.IsAttachedToVisualTree() &&
                       view.GetVisualDescendants().OfType<CheckBox>()
                           .Any(control => Equals(control.Content, ParticipantName));
            }, NestedPickerError);
            return (ParticipantPickerView)host.Dialog!.Content;
        }

        void WaitForParent()
        {
            SampleVerification.WaitUntil(() =>
            {
                window.UpdateLayout();
                return ReferenceEquals(host.Dialog?.Content, parent) && title.IsAttachedToVisualTree();
            }, NestedMeetingError);
            SampleVerification.Require(title.Text == NestedMeetingTitle && viewModel.Title == NestedMeetingTitle,
                NestedMeetingError);
        }
    }

    private static void VerifyMeetingPickerContract(AppShellSession session)
    {
        var existing = new Participant(1, ParticipantName);
        var selected = new Participant(2, "Ivan Petrov");
        var picker = new TestMeetingParticipantPicker(selected);
        var draft = new MeetingDraft(NestedMeetingTitle, "18 December, 14:00", [existing]);
        MeetingViewModel? form = null;
        var result = session.Modals.ShowAsync<MeetingDraft, MeetingDraft>(draft, context =>
        {
            form = new MeetingViewModel(context, picker);
            return new TextBlock();
        }, ModalPresentation.Dialog);

        SampleVerification.WaitUntil(() => form is not null, MeetingPickerContractError);
        var selection = form!.PickParticipantsAsync();
        SampleVerification.WaitUntil(() => selection.IsCompleted, MeetingPickerContractError);
        selection.GetAwaiter().GetResult();
        SampleVerification.Require(
            picker.Input is [var first] && first == existing && form.Participants is [var second] && second == selected,
            MeetingPickerContractError);

        form.Save();
        SampleVerification.Require(SampleVerification.Complete(result) is OverlayResult<MeetingDraft>.Completed saved &&
                                   saved.Value.Participants is [var applied] && applied == selected,
            MeetingPickerContractError);
    }
}
