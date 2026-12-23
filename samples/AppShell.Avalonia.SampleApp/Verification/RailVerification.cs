namespace AppShell.Avalonia.SampleApp.Verification;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Interactivity;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.SampleApp.Views;

internal static class RailVerification
{
    private const string MissingLayout = "Every built-in menu must be selectable in the sample.";
    private const string Missing = "The menu selector must expose both native rail modes.";
    private const string StateLost = "Expanding the rail must retain the current editor and its section.";
    private const string MissingToggle = "The side rail must have a visible toggle.";
    private const string MissingTemplate = "The selected menu template must be mounted inside the active layout.";
    private const string WrongLabel = "The layout picker must show the current adaptive menu.";
    private const string MissingOverflow = "Compact menus must expose hidden sections through the More button.";
    private const string DuplicateOverflow = "The compact status selector must not need a second overflow button.";

    internal static void Run(MainWindow window)
    {
        var shell = window.ShellControl;
        var section = shell.SelectedSection!;
        var editor = section.CurrentPage!;
        var picker = ((Control)shell.Footer!).GetVisualDescendants().OfType<ComboBox>()
            .SingleOrDefault(box => box.Name == "LayoutPicker") ?? throw new InvalidOperationException(Missing);
        var custom = ((Control)shell.Footer!).GetVisualDescendants().OfType<ToggleButton>()
                     .SingleOrDefault(button => button.Name == "CustomMenu") ??
                     throw new InvalidOperationException(MissingTemplate);
        SampleVerification.Require(picker.IsEffectivelyVisible, Missing);
        var offered = picker.Items.OfType<ComboBoxItem>().Select(item => item.Tag).OfType<NavigationMenu>()
            .Append(NavigationMenu.Rail).ToHashSet();
        SampleVerification.Require(offered.SetEquals(Enum.GetValues<NavigationMenu>()), MissingLayout);
        var detached = false;
        editor.DetachedFromVisualTree += OnDetached;
        try
        {
            custom.IsChecked = true;
            window.Width = 320;
            Layout();
            var status = ((Control)shell.Footer!).GetVisualDescendants().OfType<ShellNavigationView>().Single();
            SampleVerification.Require(!status.GetVisualDescendants().OfType<Button>()
                .Any(b => b.Name == "PART_OverflowButton" && b.IsEffectivelyVisible), DuplicateOverflow);
            picker.SelectedIndex = 3;
            Layout();
            VerifyMenu(NavigationMenu.Bar);
            custom.IsChecked = false;
            Layout();
            SampleVerification.Require(shell.NavigationMenu == NavigationMenu.Bar, Missing);
            custom.IsChecked = true;
            picker.SelectedIndex = 0;
            Layout();
            foreach (var (width, kind) in new[]
                     {
                         (420, NavigationMenu.Bar), (600, NavigationMenu.Drawer), (760, NavigationMenu.Tabs),
                         (1000, NavigationMenu.Rail), (1240, NavigationMenu.Sidebar)
                     })
            {
                window.Width = width;
                Layout();
                SampleVerification.Require(shell.NavigationMenu == kind, MissingTemplate);
                SampleVerification.Require(picker.GetVisualDescendants().OfType<TextBlock>()
                    .Any(text => text.IsEffectivelyVisible && text.Text?.Contains(kind.ToString(),
                        StringComparison.Ordinal) == true), WrongLabel);
                VerifyMenu(kind);
            }

            foreach (var option in picker.Items.OfType<ComboBoxItem>())
            {
                if (option.Tag is NavigationMenu kind)
                {
                    picker.SelectedItem = option;
                    Layout();
                    SampleVerification.Require(shell.NavigationMenu == kind, MissingTemplate);
                    VerifyMenu(kind);
                    custom.IsChecked = false;
                    Layout();
                    SampleVerification.Require(shell.NavigationMenu == kind, MissingTemplate);
                    custom.IsChecked = true;
                    Layout();
                }
            }

            foreach (var mode in new[] { SplitViewDisplayMode.CompactInline, SplitViewDisplayMode.CompactOverlay })
            {
                picker.SelectedIndex = mode == SplitViewDisplayMode.CompactInline ? 1 : 2;
                Layout();
                var toggle = shell.GetVisualDescendants().OfType<Button>()
                                 .SingleOrDefault(b => b.Name == "PART_RailToggle" && b.IsEffectivelyVisible)
                             ?? throw new InvalidOperationException(MissingToggle);
                var split = toggle.GetVisualAncestors().OfType<SplitView>().First();
                SampleVerification.Require(split.DisplayMode == mode && !split.IsPaneOpen, Missing);
                toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Layout();
                SampleVerification.Require(shell.NavigationMenu == NavigationMenu.Rail && split.IsPaneOpen, Missing);
                VerifyMenu(NavigationMenu.Rail);
                toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Layout();
                SampleVerification.Require(!split.IsPaneOpen, Missing);
            }

            var originalWidth = window.Width;
            picker.SelectedIndex = 1;
            window.Width = 420;
            Layout();
            SampleVerification.Require(picker.SelectedIndex == 2 &&
                                       picker.Items[1] is ComboBoxItem { IsEnabled: false }, Missing);
            window.Width = originalWidth;
            Layout();
            SampleVerification.Require(picker.Items[1] is ComboBoxItem { IsEnabled: true }, Missing);

            picker.SelectedIndex = 0;
            custom.IsChecked = false;
            Layout();
            SampleVerification.Require(shell.NavigationMenu == NavigationMenu.Sidebar, Missing);
        }
        finally
        {
            editor.DetachedFromVisualTree -= OnDetached;
        }

        void OnDetached(object? sender, EventArgs args) => detached = true;

        void VerifyMenu(NavigationMenu kind)
        {
            if (kind is NavigationMenu.Bar or NavigationMenu.Tabs)
            {
                var panel = shell.ItemsPanelRoot;
                SampleVerification.Require(panel?.GetVisualAncestors().OfType<NavigationItemsPresenter>().Any() == true,
                    MissingTemplate);
                var more = panel?.GetVisualDescendants().OfType<Button>()
                    .SingleOrDefault(button => button.Name == "PART_OverflowButton");
                SampleVerification.Require(panel is not null && panel.IsAttachedToVisualTree() &&
                                           shell.ContainerFromIndex(0) is TabItem, MissingOverflow);
                if (kind == NavigationMenu.Bar && window.Width <= 420)
                {
                    SampleVerification.Require(more is { IsEffectivelyVisible: true, Flyout: MenuFlyout flyout } &&
                                               flyout.Items.Count > 0, MissingOverflow);
                }

                return;
            }

            if (kind is not (NavigationMenu.Drawer or NavigationMenu.Rail or NavigationMenu.Sidebar))
            {
                return;
            }

            if (kind == NavigationMenu.Drawer)
            {
                var drawerToggle = shell.GetVisualDescendants().OfType<Button>()
                    .Single(b => b.Name == "PART_NavigationToggle" && b.IsEffectivelyVisible);
                drawerToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Layout();
            }

            var items = shell.GetVisualDescendants().OfType<ItemsControl>()
                .SingleOrDefault(c => c.Name == "CustomSections" && c.IsEffectivelyVisible);
            SampleVerification.Require(items is not null && ReferenceEquals(items.DataContext, shell) &&
                                       items.ItemCount == shell.NavigationItems.Count, MissingTemplate);
            if (kind == NavigationMenu.Drawer)
            {
                shell.BackCommand.Execute(null);
                Layout();
            }
        }

        void Layout()
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
            SampleVerification.Require(!detached && ReferenceEquals(section, shell.SelectedSection) &&
                                       ReferenceEquals(editor, section.CurrentPage), StateLost);
        }
    }
}
