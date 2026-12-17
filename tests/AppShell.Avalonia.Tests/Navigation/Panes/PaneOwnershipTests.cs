namespace AppShell.Avalonia.Tests.Navigation.Panes;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Navigation.Panes;

public sealed class PaneOwnershipTests
{
    [AvaloniaFact]
    public void ExternalAvailability_CannotDisagreeWithDeclarativeFlag()
    {
        // Arrange
        var host = new Panel();
        var detail = new Border();
        var primary = new Border();
        Pane.SetIsPrimary(primary, true);
        Pane.SetMinSharedWidth(detail, 720);
        Pane.SetIsAvailable(detail, false);
        host.Children.Add(primary);
        host.Children.Add(detail);

        // Act
        var state = Pane.GetState(detail)!;
        Action write = () => ((NavigationPane)state).IsAvailable = true;
        write.Should().Throw<InvalidOperationException>();
        state.Select();

        // Assert
        (Pane.GetIsAvailable(detail), state.IsAvailable, state.IsSelected).Should().Be((false, false, false));
    }

    [AvaloniaFact]
    public void Back_InitialCompanionWithoutPrimary_DoesNotHideEverything()
    {
        // Arrange
        var host = new Panel();
        var detail = new Border();
        Pane.SetMinSharedWidth(detail, 1800);
        host.Children.Add(detail);
        var window = PaneTests.Show(host);
        try
        {
            Pane.GetState(detail)!.Select();
            // Act
            var back = Pane.GetGroup(host)!.BackCommand;
            back.Execute(null);
            // Assert
            detail.IsEffectivelyVisible.Should().BeTrue();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Host_RegularGroupCannotInsertPhantomPanelIntoXamlGroup()
    {
        // Arrange
        var host = new Panel();
        var primary = new Border();
        var companion = new Border();
        Pane.SetIsPrimary(primary, true);
        Pane.SetMinSharedWidth(companion, 1800);
        host.Children.Add(primary);
        host.Children.Add(companion);
        var window = PaneTests.Show(host);
        try
        {
            // Act
            var group = (PaneGroup)Pane.GetGroup(host)!;
            Action add = () => group.Add(1800);
            Action resize = () => group.Resize(99);
            // Assert
            add.Should().Throw<InvalidOperationException>();
            resize.Should().Throw<InvalidOperationException>();
            primary.IsVisible.Should().BeTrue();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void PublicSelect_WideFlagShouldReflectWhatWillBeKeptOnCollapse()
    {
        // Arrange
        var group = new PaneGroup();
        var reader = group.Add(600);
        group.Resize(900);
        // Act
        reader.Select();
        var selectedBeforeCollapse = reader.IsSelected;
        group.Resize(450);
        // Assert
        (selectedBeforeCollapse, reader.IsSelected).Should().Be((true, true));
    }

    [AvaloniaFact]
    public void Detach_ClearedStateProperty_DoesNotLeaveAnOrphanInTheHost()
    {
        // Arrange
        var root = new Panel();
        var primary = new Border();
        Pane.SetIsPrimary(primary, true);
        root.Children.Add(primary);
        var original = Pane.GetState(primary)!;

        // Act
        primary.ClearValue(Pane.StateProperty);
        root.Children.Remove(primary);

        // Assert
        original.IsAvailable.Should().BeFalse();
        Pane.GetGroup(root).Should().BeNull();
    }
}
