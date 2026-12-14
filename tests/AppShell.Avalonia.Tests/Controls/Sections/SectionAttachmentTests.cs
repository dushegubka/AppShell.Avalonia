namespace AppShell.Avalonia.Tests.Controls.Sections;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.LogicalTree;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Tests.Controls.Sections.Support;

public sealed class SectionAttachmentTests
{
    [AvaloniaFact]
    public async Task SelectItemCommand_ReadySection_QueriesContextualBackOnce()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var command = new CountingCommand();
        AppShell.SetBackHandler(fixture.OtherSection.CurrentPage!, command);

        // Act
        fixture.Shell.SelectItemCommand.Execute(fixture.OtherSection);

        // Assert
        fixture.Shell.SelectedSection.Should().BeSameAs(fixture.OtherSection);
        fixture.Session.Navigation.CanGoBack.Should().BeTrue();
        command.CanExecuteCalls.Should().Be(1);
        command.Parameters.Should().BeEmpty();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReplaceSection_InlineItem_ReleasesOldSectionAndAdoptsReplacement(bool active)
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var shell = fixture.Shell;
        var index = active ? 0 : 1;
        var previous = active ? fixture.Section : fixture.OtherSection;
        var replacement = SectionActivationFixture.EagerSection();
        replacement.Id = "replacement";
        shell.DataContext = new object();
        Dispatcher.UIThread.RunJobs();

        // Act
        shell.Items[index] = replacement;
        fixture.Window.UpdateLayout();
        var updated = new object();
        shell.DataContext = updated;

        // Assert
        previous.Parent.Should().BeNull();
        previous.DataContext.Should().BeNull();
        ((ILogical)previous).IsAttachedToLogicalTree.Should().BeFalse();
        replacement.Parent.Should().BeSameAs(shell);
        replacement.DataContext.Should().BeSameAs(updated);
        shell.SelectedItem = replacement;
        fixture.Window.UpdateLayout();
        replacement.IsAttachedToVisualTree().Should().BeTrue();
    }

    [AvaloniaFact]
    public async Task ReapplyTemplate_SelectedSection_ShowsSamePageAndStillSwitches()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var shell = fixture.Shell;
        var original = shell.Template;
        var page = fixture.Section.CurrentPage!;
        Dispatcher.UIThread.RunJobs();

        // Act
        shell.Template = new FuncControlTemplate<AppShell>((_, _) => new Border());
        fixture.Window.UpdateLayout();
        shell.Template = original;
        fixture.Window.UpdateLayout();

        // Assert
        shell.SelectedContent.Should().BeSameAs(fixture.Section);
        fixture.Section.CurrentPage.Should().BeSameAs(page);
        page.IsAttachedToVisualTree().Should().BeTrue();
        shell.SelectedIndex = 1;
        fixture.Window.UpdateLayout();
        page.IsAttachedToVisualTree().Should().BeFalse();
        shell.SelectedIndex = 0;
        fixture.Window.UpdateLayout();
        page.IsAttachedToVisualTree().Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SwitchPlacement_InlineSection_RemainsAChildOfTheShell(bool customHeader)
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var shell = fixture.Shell;
        var first = fixture.Section;
        var second = fixture.OtherSection;
        if (customHeader)
        {
            shell.ItemTemplate = new FuncDataTemplate<ShellSection>((section, _) =>
                new TextBlock { Text = section.Header?.ToString() });
            fixture.Window.UpdateLayout();
        }

        Dispatcher.UIThread.RunJobs();
        var detached = 0;
        second.DetachedFromLogicalTree += (_, _) => detached++;

        // Act
        shell.TabStripPlacement = Dock.Left;
        fixture.Window.UpdateLayout();
        shell.SelectedIndex = 1;
        fixture.Window.UpdateLayout();
        shell.TabStripPlacement = Dock.Top;
        fixture.Window.UpdateLayout();

        // Assert
        first.Parent.Should().BeSameAs(shell);
        second.Parent.Should().BeSameAs(shell);
        second.IsAttachedToVisualTree().Should().BeTrue();
        first.IsAttachedToVisualTree().Should().BeFalse();
        detached.Should().Be(0);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SwitchSection_RepeatedSelection_KeepsPageInLogicalTree(bool useNavigator)
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var first = fixture.Section;
        var second = fixture.OtherSection;
        var page = first.CurrentPage!;
        var attached = 0;
        var detached = 0;
        first.AttachedToLogicalTree += (_, _) => attached++;
        first.DetachedFromLogicalTree += (_, _) => detached++;

        // Act
        for (var index = 0; index < 6; index++)
        {
            var next = index % 2 == 0 ? second : first;
            if (useNavigator)
            {
                var result = await fixture.Session.Navigation.SelectSectionAsync(new ShellSectionId(next.Id!))
                    .WaitAsync(SectionAttachmentFixture.Timeout);
                result.Should().Be(NavigationResult.Completed);
            }
            else
            {
                fixture.Shell.SelectedItem = next;
            }

            fixture.Window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            fixture.Shell.SelectedContent.Should().BeSameAs(next);
            next.IsAttachedToVisualTree().Should().BeTrue();
            (next == first ? second : first).IsAttachedToVisualTree().Should().BeFalse();
        }

        // Assert
        first.CurrentPage.Should().BeSameAs(page);
        detached.Should().Be(0);
        attached.Should().Be(0);
    }

    [AvaloniaFact]
    public async Task ChangeDataContext_InactiveSection_StillInheritsFromShell()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var first = fixture.Section;
        fixture.Shell.DataContext = new object();
        var updated = new object();

        // Act
        fixture.Shell.SelectedIndex = 1;
        fixture.Window.UpdateLayout();
        fixture.Shell.DataContext = updated;

        // Assert
        first.CurrentPage!.DataContext.Should().BeSameAs(updated);
        ((ILogical)first).IsAttachedToLogicalTree.Should().BeTrue();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RemoveSection_AfterSelection_ReleasesPageAndAllowsReuse(bool active)
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var first = fixture.Section;
        if (!active)
        {
            fixture.Shell.SelectedIndex = 1;
            fixture.Window.UpdateLayout();
        }

        var detached = 0;
        var page = first.CurrentPage!;
        page.DetachedFromLogicalTree += (_, _) => detached++;

        // Act
        fixture.Shell.Items.Remove(first);
        fixture.Window.UpdateLayout();

        // Assert
        detached.Should().Be(1);
        first.Parent.Should().BeNull();
        ((ILogical)page).IsAttachedToLogicalTree.Should().BeFalse();
        fixture.Shell.Items.Add(first);
        fixture.Shell.SelectedItem = first;
        fixture.Window.UpdateLayout();
        fixture.Shell.SelectedContent.Should().BeSameAs(first);
        first.CurrentPage.Should().BeSameAs(page);
        ((ILogical)page).IsAttachedToLogicalTree.Should().BeTrue();
    }
}
