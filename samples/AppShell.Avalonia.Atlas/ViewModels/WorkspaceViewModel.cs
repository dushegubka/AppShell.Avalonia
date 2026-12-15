namespace AppShell.Avalonia.Atlas.ViewModels;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Atlas.Fieldwork;
using Missions;
using Radio;

public sealed class WorkspaceViewModel
{
    private readonly INavigator _navigation;
    private static readonly ShellSectionId _missions = new("missions");

    private static readonly ModalPresentation _presentation =
        new ModalPresentation.Adaptive(680, ModalPlacement.BottomSheet, ModalPlacement.Dialog);

    public WorkspaceViewModel(Expedition expedition, INavigator navigation, BoardViewModel board, InboxViewModel inbox)
    {
        Expedition = expedition;
        _navigation = navigation;
        Board = board;
        Inbox = inbox;
    }

    public Expedition Expedition { get; }
    public BoardViewModel Board { get; }
    public InboxViewModel Inbox { get; }
    public Task AllMissions() => _navigation.SelectSectionAsync(_missions);
    public Task OpenMission(Mission mission) => OpenEntry(mission.Id);

    public Task OpenEntry(int id) =>
        _navigation.PushAsync(AppShellPages.Mission, id, PageOptions.JoinDuplicates(id));

    public async Task CreateMission()
    {
        var seed = new MissionPlan(string.Empty, Expedition.Sites[0], Expedition.Crew[0]);
        var result = await _navigation.Modals.ShowAsync(AppShellOverlays.Plan, seed, _presentation);
        if (result is OverlayResult<MissionPlan>.Completed accepted)
        {
            var mission = Expedition.Plan(accepted.Value);
            await OpenMission(mission);
        }
    }

    public Task ShowSite(Site site) =>
        ShowBrief(new Brief(site.Title, site.Coordinates, site.Description,
            Expedition.Missions.Where(item => item.Plan.Site == site).ToArray()));

    public Task ShowMember(CrewMember member) =>
        ShowBrief(new Brief(member.Name, member.Role, member.CallSign,
            Expedition.Missions.Where(item => item.Plan.Owner == member).ToArray()));

    private async Task ShowBrief(Brief brief)
    {
        var result = await _navigation.BottomSheets.ShowAsync(AppShellOverlays.Brief, brief);
        if (result is OverlayResult<int>.Completed selected)
        {
            await OpenEntry(selected.Value);
        }
    }
}
