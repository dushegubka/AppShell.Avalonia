namespace AppShell.Avalonia.Tests.Navigation.Panes;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Panes;

public sealed class PaneGroupTests
{
    [Theory]
    [InlineData(0, false, false)]
    [InlineData(799, false, false)]
    [InlineData(800, true, false)]
    [InlineData(1199, true, false)]
    [InlineData(1200, true, true)]
    public void Resize_AtBreakpoints_RevealsCompanions(double width, bool listVisible, bool detailVisible)
    {
        // Arrange
        var group = new PaneGroup();
        var list = group.Add(800);
        var detail = group.Add(1200);

        // Act
        group.Resize(width);

        // Assert
        group.Primary.IsVisible.Should().BeTrue();
        list.IsVisible.Should().Be(listVisible);
        detail.IsVisible.Should().Be(detailVisible);
    }

    [Fact]
    public void Back_ResizedSelection_RestoresPrimaryWithoutHidingPinnedList()
    {
        // Arrange
        var group = new PaneGroup();
        var list = group.Add(800);
        var detail = group.Add(1200);
        detail.SelectCommand.Execute(null);
        group.Resize(1200);
        group.BackCommand.CanExecute(null).Should().BeFalse();

        // Act
        group.Resize(800);
        detail.IsSelected.Should().BeTrue();
        group.Primary.IsVisible.Should().BeFalse();
        list.IsVisible.Should().BeTrue();
        group.BackCommand.CanExecute(null).Should().BeTrue();
        group.BackCommand.Execute(null);

        // Assert
        group.Primary.IsSelected.Should().BeTrue();
        list.IsVisible.Should().BeTrue();
        detail.IsVisible.Should().BeFalse();
        group.BackCommand.CanExecute(null).Should().BeFalse();
    }

    [Fact]
    public void Availability_RevokedSelection_DoesNotReappearOrAcceptCommands()
    {
        // Arrange
        var group = new PaneGroup();
        var detail = group.Add(800);
        detail.Select();

        // Act
        detail.IsAvailable = false;
        group.Resize(1200);
        detail.SelectCommand.Execute(null);

        // Assert
        detail.IsVisible.Should().BeFalse();
        detail.SelectCommand.CanExecute(null).Should().BeFalse();
        group.Primary.IsSelected.Should().BeTrue();
    }

    [Fact]
    public void Resize_InvalidWidth_KeepsSelection()
    {
        // Arrange
        var group = new PaneGroup();
        var panel = group.Add(600);
        panel.Select();

        // Act
        Action resize = () => group.Resize(double.NaN);

        // Assert
        resize.Should().Throw<ArgumentOutOfRangeException>();
        panel.IsVisible.Should().BeTrue();
    }
}
