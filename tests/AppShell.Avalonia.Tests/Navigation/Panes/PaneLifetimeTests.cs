namespace AppShell.Avalonia.Tests.Navigation.Panes;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Panes;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;

public sealed class PaneLifetimeTests
{
    [AvaloniaFact]
    public void Visibility_WhileCollapsed_DoesNotOverwriteCurrentBinding()
    {
        // Arrange
        var owner = new Panel();
        var panel = new Panel { Width = 410, Height = 300 };
        var first = new Border();
        var second = new Border();
        using var binding = second.Bind(Visual.IsVisibleProperty, owner.GetObservable(Visual.IsVisibleProperty));
        Pane.SetIsPrimary(first, true);
        Pane.SetMinSharedWidth(second, 720);
        panel.Children.Add(first);
        panel.Children.Add(second);
        var window = PaneTests.Show(panel);
        try
        {
            // Act
            owner.IsVisible = false;
            owner.IsVisible = true;

            // Assert
            second.IsVisible.Should().BeFalse();
            owner.IsVisible = false;
            Pane.GetState(second)!.Select();
            second.IsVisible.Should().BeFalse();
            Pane.SetMinSharedWidth(second, null);
            second.IsVisible.Should().BeFalse();
            owner.IsVisible = true;
            second.IsVisible.Should().BeTrue();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void RemovePrimary_SelectedCompanionRemainsReachableWhileReplacingRoot()
    {
        // Arrange
        var panel = new Panel { Width = 400, Height = 300 };
        var root = new Border();
        var details = new Border();
        Pane.SetIsPrimary(root, true);
        Pane.SetMinSharedWidth(details, 750);
        panel.Children.Add(root);
        panel.Children.Add(details);
        var window = PaneTests.Show(panel);
        try
        {
            var back = Pane.GetGroup(panel)!.BackCommand;
            var old = Pane.GetState(root)!.SelectCommand;
            Pane.GetState(details)!.Select();

            // Act
            panel.Children.Remove(root);
            old.Execute(null);
            back.Execute(null);

            // Assert
            details.IsVisible.Should().BeTrue();
            back.CanExecute(null).Should().BeFalse();
            old.CanExecute(null).Should().BeFalse();
            var replacement = new Border();
            Pane.SetIsPrimary(replacement, true);
            panel.Children.Add(replacement);
            back.CanExecute(null).Should().BeTrue();
            back.Execute(null);
            replacement.IsVisible.Should().BeTrue();
            details.IsVisible.Should().BeFalse();
            old.CanExecute(null).Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Back_InnerSelectionIsHandledBeforeParent_AndHiddenGroupsDoNotIntercept()
    {
        // Arrange
        var outer = new Panel { Width = 410, Height = 300 };
        var inner = new Panel();
        var list = new Border();
        var detail = new Border();
        var inspector = new Border();
        Pane.SetIsPrimary(list, true);
        Pane.SetMinSharedWidth(inner, 700);
        Pane.SetIsPrimary(detail, true);
        Pane.SetMinSharedWidth(inspector, 600);
        inner.Children.Add(detail);
        inner.Children.Add(inspector);
        outer.Children.Add(list);
        outer.Children.Add(inner);
        var window = PaneTests.Show(outer);
        try
        {
            var back = Pane.GetGroup(outer)!.BackCommand;
            Pane.GetState(inner)!.Select();
            window.UpdateLayout();
            Pane.GetState(inspector)!.Select();

            // Act
            back.Execute(null);

            // Assert
            detail.IsEffectivelyVisible.Should().BeTrue();
            inspector.IsVisible.Should().BeFalse();
            list.IsVisible.Should().BeFalse();
            back.Execute(null);
            list.IsVisible.Should().BeTrue();
            Pane.GetState(inspector)!.Select();
            back.CanExecute(null).Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AddOuterGroupAfterShow_ConnectsExistingNestedCommandsAndObservesVisibility()
    {
        // Arrange
        var root = new Panel();
        var nested = new Panel { Width = 400 };
        var detail = new Border();
        var main = new Border();
        Pane.SetIsPrimary(main, true);
        Pane.SetMinSharedWidth(detail, 660);
        nested.Children.Add(main);
        nested.Children.Add(detail);
        var wrapper = new Border { Child = nested };
        root.Children.Add(wrapper);
        var window = PaneTests.Show(root);
        try
        {
            Pane.GetState(detail)!.Select();

            // Act
            Pane.SetIsPrimary(wrapper, true);
            var first = Pane.GetGroup(root)!.BackCommand;
            first.CanExecute(null).Should().BeTrue();
            Pane.SetIsPrimary(wrapper, false);
            var primary = new Border();
            root.Children.Add(primary);
            Pane.SetIsPrimary(primary, true);
            var back = Pane.GetGroup(root)!.BackCommand;

            // Assert
            first.CanExecute(null).Should().BeFalse();
            back.CanExecute(null).Should().BeTrue();
            var reported = new List<bool>();
            back.CanExecuteChanged += (_, _) => reported.Add(back.CanExecute(null));
            wrapper.IsVisible = false;
            wrapper.IsVisible = true;
            reported.Should().Equal(false, true);
            back.Execute(null);
            detail.IsVisible.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }
}
