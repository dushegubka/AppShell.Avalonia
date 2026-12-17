namespace AppShell.Avalonia.Tests.Navigation.Pages;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Lifecycle;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.Sections.Support;

public sealed class NavigationOverheadTests
{
    private static readonly ShellSectionId _main = new("main");
    private const int Samples = 12;
    private const int AllocationTolerance = 1024;

    [AvaloniaTheory(Timeout = 20000)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Request_WithUnchangedSections_AllocationDoesNotScaleWithRetainedOwners(bool push)
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var navigation = fixture.Session.Navigation;
        var request = new ShellPageRequest("detail");
        await navigation.GetCurrentPageScopeAsync();
        await MeasureAsync(navigation, request, push);
        var small = await MeasureAsync(navigation, request, push);
        for (var index = 0; index < 32; index++)
        {
            var section = new ShellSection { Content = new ContentPage(), PageTransition = null };
            AppShell.SetLifecycle(section, new ShellLifecycle());
            fixture.Shell.Items.Add(section);
            fixture.Shell.SelectedItem = section;
            (await navigation.GetCurrentPageScopeAsync()).Should().NotBeNull();
        }

        fixture.Shell.SelectedIndex = 0;
        fixture.Window.UpdateLayout();
        await MeasureAsync(navigation, request, push);

        // Act
        var large = await MeasureAsync(navigation, request, push);

        // Assert
        large.Should().BeLessThanOrEqualTo(small + AllocationTolerance,
            "a stable section collection does not require new lists of scopes or lifecycle owners per request");
    }

    [AvaloniaFact(Timeout = 20000)]
    public async Task Push_DeepStack_DoesNotAllocateSnapshotsOfAllRetainedPages()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var navigation = fixture.Session.Navigation;
        var request = new ShellPageRequest("detail");
        await navigation.GetCurrentPageScopeAsync();
        await MeasureAsync(navigation, request, true);
        var shallow = await MeasureAsync(navigation, request, true);
        for (var index = 0; index < 80; index++)
        {
            await fixture.Section.PushAsync(new ContentPage());
            (await navigation.GetCurrentPageScopeAsync()).Should().NotBeNull();
        }

        await MeasureAsync(navigation, request, true);

        // Act
        var deep = await MeasureAsync(navigation, request, true);

        // Assert
        deep.Should().BeLessThanOrEqualTo(shallow + AllocationTolerance,
            "one additional page should not require multiple copies of the underlying stack");
        fixture.Section.StackDepth.Should().Be(81);
    }

    [AvaloniaFact(Timeout = 20000)]
    public async Task Push_OneOwnerPerSection_DoesNotBuildAnIndexOfUntrackedNativeHistory()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var navigation = fixture.Session.Navigation;
        var request = new ShellPageRequest("detail");
        await MeasureAsync(navigation, request, true);
        fixture.Shell.SelectedItem = fixture.OtherSection;
        (await navigation.GetCurrentPageScopeAsync()).Should().NotBeNull();
        fixture.Shell.SelectedItem = fixture.Section;
        for (var index = 0; index < 128; index++)
        {
            await fixture.Section.PushAsync(new ContentPage());
        }

        fixture.Window.UpdateLayout();
        (await navigation.GetCurrentPageScopeAsync()).Should().NotBeNull();

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();
        var result = await navigation.PushAsync(request);
        var first = GC.GetAllocatedBytesForCurrentThread() - before;
        await navigation.GoBackAsync();
        var repeated = await MeasureAsync(navigation, request, true);

        // Assert
        result.Should().Be(NavigationResult.Completed);
        first.Should().BeLessThanOrEqualTo(repeated + AllocationTolerance,
            "a scope in another section should not force indexing a stack with only one owner");
    }

    private static async Task<long> MeasureAsync(INavigator navigation, ShellPageRequest request, bool push)
    {
        var allocations = new long[Samples];
        for (var index = 0; index < Samples; index++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var status = push ? await navigation.PushAsync(request) : await navigation.SelectSectionAsync(_main);
            allocations[index] = GC.GetAllocatedBytesForCurrentThread() - before;
            status.Should().Be(NavigationResult.Completed);
            if (push)
            {
                (await navigation.GoBackAsync()).Should().Be(NavigationResult.Completed);
            }
        }

        Array.Sort(allocations);
        return allocations[Samples / 2];
    }
}
