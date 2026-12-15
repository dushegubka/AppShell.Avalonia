namespace AppShell.Avalonia.Atlas.Tests.Scenarios;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Atlas.Views.Sections;
using global::AppShell.Avalonia.Atlas.ViewModels.Missions;
using global::AppShell.Avalonia.Atlas.ViewModels.Radio;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;

public sealed class WorkspaceTests
{
    [AvaloniaFact]
    public async Task OpenSignal_SwitchWhileReadingObservation_ReplacesRegionAndBackClearsIt()
    {
        // Arrange
        await using var atlas = new AtlasWindow();
        var inbox = atlas.Model.Inbox;
        var signals = atlas.Model.Expedition.Signals;
        await inbox.Open(signals[0]);
        var first = await atlas.VisibleAsync<SignalViewModel>();
        await first.OpenObservation();

        // Act
        await inbox.Open(signals[1]);
        var second = await atlas.VisibleAsync<SignalViewModel>();
        await atlas.Navigation.GoBackAsync();

        // Assert
        second.Signal.Id.Should().Be(signals[1].Id);
        inbox.Reader.Current.CurrentContent.Should().BeNull();
        atlas.Model.Expedition.UnreadCount.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task FollowLink_FromRadio_BackRestoresTheOpenMessage()
    {
        // Arrange
        await using var atlas = new AtlasWindow();
        await atlas.Model.Inbox.Open(atlas.Model.Expedition.Signals[0]);
        var signal = await atlas.VisibleAsync<SignalViewModel>();

        // Act
        await signal.OpenMission();
        var opened = await atlas.VisibleAsync<MissionViewModel>();
        await atlas.Navigation.GoBackAsync();
        atlas.Window.UpdateLayout();
        var board = atlas.Window.GetVisualDescendants().OfType<BoardPage>().Single();
        var back = board.FindControl<Button>("BackToRadio")!;
        back.IsEffectivelyVisible.Should().BeTrue();
        await atlas.Navigation.GoBackAsync();

        // Assert
        opened.Mission.Id.Should().Be(signal.Signal.MissionId);
        (await atlas.VisibleAsync<SignalViewModel>()).Should().BeSameAs(signal);
    }

    [AvaloniaFact]
    public async Task Report_BackWithDraft_StaysAndThenDiscardsWithoutChangingMission()
    {
        // Arrange
        await using var atlas = new AtlasWindow();
        await atlas.Model.OpenMission(atlas.Model.Expedition.Missions[0]);
        var details = await atlas.VisibleAsync<MissionViewModel>();
        var report = details.WriteReport();
        var editor = await atlas.VisibleAsync<ReportViewModel>();
        editor.Text = "Черновик";

        // Act
        var leave = atlas.Navigation.GoBackAsync();
        (await atlas.VisibleAsync<DiscardViewModel>()).Stay();
        var declined = await leave;
        var draft = (await atlas.VisibleAsync<ReportViewModel>()).Text;
        var discard = atlas.Navigation.GoBackAsync();
        (await atlas.VisibleAsync<DiscardViewModel>()).Discard();
        await discard;
        await report;

        // Assert
        declined.Should().Be(NavigationResult.Rejected);
        draft.Should().Be("Черновик");
        details.Mission.IsComplete.Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task FollowLink_MissingMission_RejectsBeforeSwitchingSection()
    {
        // Arrange
        await using var atlas = new AtlasWindow();
        var before = atlas.Navigation.Current;

        // Act
        var result = await atlas.Navigation.OpenAsync(new Uri("atlas://missions/999"));

        // Assert
        result.Should().Be(NavigationResult.Rejected);
        atlas.Navigation.Current.Should().Be(before);
    }

    [AvaloniaFact]
    public async Task Report_DiscardOnSectionChange_ClearsDraftWhenReturning()
    {
        // Arrange
        await using var atlas = new AtlasWindow();
        var home = atlas.Navigation.Current.Section!.Value;
        await atlas.Model.OpenMission(atlas.Model.Expedition.Missions[0]);
        var details = await atlas.VisibleAsync<MissionViewModel>();
        var report = details.WriteReport();
        var editor = await atlas.VisibleAsync<ReportViewModel>();
        editor.Text = "Черновик";

        // Act
        var leave = atlas.Model.AllMissions();
        (await atlas.VisibleAsync<DiscardViewModel>()).Discard();
        await leave;
        await atlas.Navigation.SelectSectionAsync(home);

        // Assert
        var restored = await atlas.VisibleAsync<ReportViewModel>();
        restored.Text.Should().BeNullOrEmpty();
        await restored.Back();
        await report;
    }

    [AvaloniaFact]
    public async Task Report_AcceptAndUndo_UpdatesDetailAndLists()
    {
        // Arrange
        await using var atlas = new AtlasWindow();
        await atlas.Model.OpenMission(atlas.Model.Expedition.Missions[0]);
        var details = await atlas.VisibleAsync<MissionViewModel>();
        var count = atlas.Model.Expedition.ActiveCount;
        var report = details.WriteReport();
        var editor = await atlas.VisibleAsync<ReportViewModel>();
        editor.Text = "Толщина 48 см";

        // Act
        await editor.Save();
        var undo = await atlas.VisibleAsync<UndoViewModel>();
        var filed = details.Mission;
        undo.Undo();
        await report;

        // Assert
        filed.Report.Should().Be("Толщина 48 см");
        details.Mission.IsComplete.Should().BeFalse();
        atlas.Model.Expedition.ActiveCount.Should().Be(count);
    }

    [AvaloniaFact]
    public async Task Plan_NestedPicker_OnlyCommitsOnParentConfirmation()
    {
        // Arrange
        await using var atlas = new AtlasWindow();
        var expedition = atlas.Model.Expedition;
        var count = expedition.Missions.Count;
        var creating = atlas.Model.CreateMission();
        var plan = await atlas.VisibleAsync<PlanViewModel>();
        plan.Title = "Проверка буя";

        // Act
        var choosing = plan.ChooseOwner();
        (await atlas.VisibleAsync<CrewPickerViewModel>()).Choose(expedition.Crew[3]);
        await choosing;
        var beforeSave = expedition.Missions.Count;
        plan.Save();
        await creating;

        // Assert
        beforeSave.Should().Be(count);
        expedition.Missions[0].Plan.Owner.Should().Be(expedition.Crew[3]);
        expedition.Missions[0].Plan.Title.Should().Be("Проверка буя");
    }
}
