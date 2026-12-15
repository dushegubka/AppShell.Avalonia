namespace AppShell.Avalonia.Atlas.Tests.Scenarios;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Atlas.ViewModels.Missions;
using global::AppShell.Avalonia.Atlas.Fieldwork;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Atlas.Controls;
using global::AppShell.Avalonia.Atlas.Views.Missions;
using global::AppShell.Avalonia.Atlas.Views.Sections;
using global::AppShell.Avalonia.Overlays.Hosting;

public sealed class NavigationLayoutTests
{
    [AvaloniaFact]
    public async Task NarrowWidth_NewMissionSheet_FitsFormAndActionsWithoutScrolling()
    {
        // Arrange
        await using var atlas = new AtlasWindow(390, 570);

        // Act
        var creation = atlas.Model.CreateMission();
        var draft = await atlas.VisibleAsync<PlanViewModel>();
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        atlas.Window.UpdateLayout();
        var form = atlas.Window.GetVisualDescendants().OfType<PlanView>().Single();
        var scroll = (ScrollViewer)form.Content!;
        var viewport = scroll.Viewport.Height;
        var extent = scroll.Extent.Height;
        draft.Cancel();
        await creation;

        // Assert
        viewport.Should().BePositive();
        extent.Should().BeInRange(1, viewport + 1);
    }

    [AvaloniaFact]
    public async Task NarrowWidth_CrewPicker_FitsInsideDialogWithoutClipping()
    {
        // Arrange
        await using var atlas = new AtlasWindow(390, 570);
        var creation = atlas.Model.CreateMission();
        var draft = await atlas.VisibleAsync<PlanViewModel>();

        // Act
        var choosing = draft.ChooseOwner();
        var picker = await atlas.VisibleAsync<CrewPickerViewModel>();
        var form = atlas.Window.GetVisualDescendants().OfType<CrewPickerView>().Single();
        var bounds = ((Control)form.Content!).Bounds;
        var width = form.Bounds.Width;
        picker.Close();
        await choosing;
        draft.Cancel();
        await creation;

        // Assert
        width.Should().BePositive();
        bounds.Left.Should().BeGreaterThanOrEqualTo(0);
        bounds.Right.Should().BeLessThanOrEqualTo(width);
    }

    [AvaloniaFact]
    public async Task Resize_WhilePlanning_SameDraftMovesFromDialogToBottomSheet()
    {
        // Arrange
        await using var atlas = new AtlasWindow();
        var creation = atlas.Model.CreateMission();
        var draft = await atlas.VisibleAsync<PlanViewModel>();
        var host = atlas.Window.GetVisualDescendants().OfType<AppShellOverlayHost>().Single();
        var wasDialog = host.Dialog is not null;
        draft.Title = "Проверка черновика";

        // Act
        atlas.Window.Width = 430;
        global::Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        var compact = await atlas.VisibleAsync<PlanViewModel>();
        var isSheet = host.BottomSheet is not null;
        compact.Save();
        await creation;

        // Assert
        wasDialog.Should().BeTrue();
        isSheet.Should().BeTrue();
        compact.Should().BeSameAs(draft);
        compact.Title.Should().Be("Проверка черновика");
    }

    [AvaloniaFact]
    public async Task NarrowWidth_FilterSheet_SelectsCompletedMissions()
    {
        // Arrange
        await using var atlas = new AtlasWindow(430);
        await atlas.Model.AllMissions();
        var board = atlas.Model.Board;

        // Act
        var opened = board.FilterMissions();
        var filter = await atlas.VisibleAsync<FilterViewModel>();
        var boardPage = atlas.Window.GetVisualDescendants().OfType<BoardPage>().Single();
        var showedUnrelatedBack = boardPage.FindControl<Button>("BackToRadio")!.IsVisible;
        var sheet = atlas.Window.GetVisualDescendants().OfType<AppShellOverlayHost>().Single().BottomSheet;
        filter.Choose(MissionFilter.Completed);
        await opened;

        // Assert
        showedUnrelatedBack.Should().BeFalse();
        sheet.Should().NotBeNull();
        board.Items.Should().NotBeEmpty().And.OnlyContain(item => item.IsComplete);
    }

    [AvaloniaFact]
    public async Task Map_OpenStation_ShowsOnlyThatStationsMissionsAndOpensSelection()
    {
        // Arrange
        await using var atlas = new AtlasWindow();
        var site = atlas.Model.Expedition.Sites[1];
        var opening = atlas.Model.ShowSite(site);
        var sheet = await atlas.VisibleAsync<BriefViewModel>();

        // Act
        var choice = sheet.Brief.Missions[0];
        sheet.Open(choice);
        await opening;

        // Assert
        sheet.Brief.Missions.Should().OnlyContain(mission => mission.Plan.Site == site);
        (await atlas.VisibleAsync<MissionViewModel>()).Mission.Should().BeSameAs(choice);
    }

    [AvaloniaFact]
    public async Task NarrowWidth_BottomNavigation_PreservesUnreadBadge()
    {
        // Arrange
        await using var atlas = new AtlasWindow(414);

        // Act
        var badge = atlas.Window.GetVisualDescendants().OfType<TabItem>()
            .SelectMany(tab => tab.GetVisualDescendants().OfType<TextBlock>())
            .Where(block => block.IsEffectivelyVisible && block.Bounds.Width > 0)
            .Select(block => block.Text);

        // Assert
        badge.Should().Contain(atlas.Model.Expedition.UnreadCount.ToString());
    }

    [AvaloniaFact]
    public async Task Desktop_SectionHeaders_ShowNamesAndUnreadCount()
    {
        // Arrange
        await using var atlas = new AtlasWindow();

        // Act
        var texts = atlas.Window.GetVisualDescendants().OfType<TabItem>()
            .SelectMany(tab => tab.GetVisualDescendants().OfType<TextBlock>())
            .Where(block => block.IsEffectivelyVisible).Select(block => block.Text).ToArray();

        // Assert
        texts.Should().Contain(["Обзор", "Задания", "Команда", "Радиограммы", "Журнал"]);
        texts.Should().Contain(atlas.Model.Expedition.UnreadCount.ToString());
    }

    [AvaloniaFact]
    public async Task NarrowWidth_SiteLabels_StayInsideChartAndDoNotOverlap()
    {
        // Arrange
        await using var atlas = new AtlasWindow(390);
        atlas.Window.UpdateLayout();
        var map = atlas.Window.GetVisualDescendants().OfType<RouteMap>().Single();

        // Act
        var markers = map.GetVisualDescendants().OfType<Button>().OrderBy(button => button.Bounds.X).ToArray();

        // Assert
        map.Bounds.Width.Should().BeInRange(330, 390);
        markers.Should().HaveCount(3);
        markers[0].Bounds.Left.Should().BeGreaterThanOrEqualTo(0);
        markers[0].Bounds.Right.Should().BeLessThan(markers[1].Bounds.Left);
        markers[1].Bounds.Right.Should().BeLessThan(markers[2].Bounds.Left);
        markers[2].Bounds.Right.Should().BeLessThanOrEqualTo(map.Bounds.Width);
    }
}
