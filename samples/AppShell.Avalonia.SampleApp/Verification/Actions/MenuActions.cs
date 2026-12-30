namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Styling;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.SampleApp.Examples;
using global::AppShell.Avalonia.SampleApp.Views.Catalog;

internal static class MenuActions
{
    internal static void Verify(RecipeId id, DemoProbe ui)
    {
        var shell = ui.Root.GetVisualDescendants().OfType<AppShell>().Single();
        ui.Wait(
            () => shell.SelectedSection?.CurrentPage is ContentPage
            {
                IsEffectivelyVisible: true, Bounds.Width: > 0, Bounds.Height: > 0
            },
            $"{id}: no visible start page.");
        switch (id)
        {
            case RecipeId.Rail:
            case RecipeId.RightRail:
                var task = ui.All<CheckBox>().First();
                ui.Click(task);
                ui.Wait(() => task.IsChecked == true, "Task was not checked.");
                var toggle = ui.All<Button>().Single(button => button.Name == "PART_RailToggle");
                var rail = toggle.GetVisualAncestors().OfType<SplitView>().First();
                var width = shell.SelectedSection!.CurrentPage!.Bounds.Width;
                ui.Click(toggle);
                ui.Wait(() => shell.IsRailExpanded && rail.IsPaneOpen, "Rail did not expand.");
                ui.Pump(320);
                var expanded = shell.SelectedSection.CurrentPage!.Bounds.Width;
                ui.Expect(id == RecipeId.RightRail ? Math.Abs(width - expanded) < 1 : expanded < width,
                    $"{id}: content width changed from {width} to {expanded}.");
                ui.Click(toggle);
                ui.Wait(() => !shell.IsRailExpanded && task.IsChecked == true, "Collapsing the rail lost a task.");
                break;
            case RecipeId.Secondary:
                var selector = ui.All<ShellNavigationView>().Single();
                var section = shell.SelectedSection;
                selector.SelectedIndex = 1;
                ui.Wait(() => ui.Has("Demo at 15:00") && shell.SelectedSection == section,
                    "Project switch lost calendar.");
                shell.SelectedIndex = 1;
                ui.Wait(() => ui.Has("Update layout") && selector.SelectedIndex == 1, "Project selection was lost.");
                break;
            case RecipeId.Brand:
                var palette = ui.All<ThemeVariantScope>().Single(scope => scope.Child == shell);
                var selected = shell.FindResource(shell.ActualThemeVariant, "Shell.Selected");
                ui.Click(ui.All<CheckBox>().Single(box => Equals(box.Content, "Dark menu")));
                ui.Wait(() => palette.ActualThemeVariant == ThemeVariant.Dark &&
                              !Equals(selected, shell.FindResource(shell.ActualThemeVariant, "Shell.Selected")),
                    "Theme did not change the selected brush.");
                break;
            case RecipeId.MenuDesign:
                SwitchMenu(ui, shell, (320, NavigationMenu.Bar), (600, NavigationMenu.Rail),
                    (900, NavigationMenu.Sidebar));
                break;
            case RecipeId.FourMenus:
                var reviewed = ui.All<CheckBox>().First();
                ui.Click(reviewed);
                SwitchMenu(ui, shell, (300, NavigationMenu.Drawer), (380, NavigationMenu.Bar),
                    (520, NavigationMenu.Rail), (720, NavigationMenu.Sidebar));
                ui.Expect(reviewed.IsChecked == true && reviewed.IsEffectivelyVisible,
                    "A menu switch reset the checklist.");
                break;
            case RecipeId.MenuHistory:
                ui.Click("320");
                ui.Click("Open product");
                ui.Wait(() => ui.Has("Capacity 24"), "Product did not open.");
                SwitchMenu(ui, shell, (720, NavigationMenu.Rail), (320, NavigationMenu.Bar));
                ui.Click("Back to catalog");
                ui.Wait(() => ui.Has("Open product"), "Back did not restore the catalog.");
                break;
            case RecipeId.MoreMenu:
                VerifyMore(ui, shell);
                break;
            case RecipeId.SectionTree:
                ui.Click("Select by ID · sales");
                ui.Wait(() => shell.SelectedSection?.Id == "sales" && ui.Has("248"),
                    "Navigation to Sales did not open its report.");
                ui.Expect(shell.NavigationTree.Single(n => n.Group != null).IsActive, "Office was not activated.");
                break;
            case RecipeId.FourEdges:
                VerifyEdges(ui, shell);
                break;
            case RecipeId.Inspector:
                var inspector = shell.Drawers.Single();
                ui.Click("320");
                ui.Wait(() => inspector.IsOpen && inspector.DrawerPlacement == DrawerPlacement.Bottom,
                    "Compact inspector did not move to the bottom.");
                ui.Click("Close");
                ui.Pump(400);
                ui.Click("Bushing");
                ui.Wait(() => ui.Has("Brass"), "Bushing properties are missing.");
                ui.Click("560");
                ui.Wait(() => inspector.DrawerPlacement == DrawerPlacement.Right && ui.Has("Brass"),
                    "Inspector lost the part while moving right.");
                break;
            default:
                VerifySearch(id, ui, shell.Drawers.Single());
                break;
        }
    }

    private static void VerifyMore(DemoProbe ui, AppShell shell)
    {
        ui.Click("300");
        Button More() => ui.All<Button>().Single(b => b.Name == "PART_OverflowButton");
        ui.Expect(More().ContentTemplate is not null &&
                  More().GetVisualDescendants().OfType<PathIcon>().Any(icon => icon.Bounds.Width > 0) &&
                  More().GetVisualDescendants().OfType<TextBlock>().Any(label => label.Text == "More") &&
                  shell.Items.OfType<ShellSection>().All(item => item.Icon is not null),
            "The default bar must show icons and labels, including More");
        var first = shell.ContainerFromIndex(0)!;
        ui.Expect(first.GetVisualDescendants().OfType<global::Avalonia.Controls.Shapes.Path>()
                .Any(path => path.Stroke is not null && path.Bounds.Width > 0 && path.Bounds.Height > 0),
            "The visible section icon must have a stroke");
        SelectHidden("Profile", 9);
        var page = shell.SelectedSection!.CurrentPage;

        ui.Click("Icon");
        ui.Expect(More().Content is PathIcon { Bounds.Width: > 0 } &&
                  More().Classes.Contains("active-section") && shell.SelectedSection.CurrentPage == page,
            "Changing to an icon lost the active section");
        SelectHidden("Files", 7);
        ui.Click("Icon + text");
        var pill = More();
        ui.Expect(pill.Theme is not null && pill.ContentTemplate is not null &&
                  pill.GetVisualDescendants().OfType<PathIcon>().Any(icon => icon.Bounds.Width > 0) &&
                  pill.GetVisualDescendants().OfType<TextBlock>().Any(label => label.Text == "More"),
            "Missing icon, label or custom theme");
        SelectHidden("Profile", 9);
        var hidden = ((MenuFlyout)pill.Flyout!).Items.Count;
        ui.Click("480");
        ui.Wait(() => ((MenuFlyout)More().Flyout!).Items.Count < hidden, "The wider bar did not expose more sections");
        ui.Click("Text");
        SelectHidden("Archive", 8);
        SelectHidden("Profile", 9);
        ui.Expect(Equals(More().Content, "More") && More().ContentTemplate is null &&
                  shell.FindResource("AppShell.NavigationButton") is ControlTheme defaultTheme &&
                  ReferenceEquals(More().Theme, defaultTheme) &&
                  shell.SelectedSection?.CurrentPage == page, "The text mode did not restore the default button");

        var example = ui.Window.GetVisualDescendants().OfType<ExampleView>().Single();
        ui.Click(example.SecondTab);
        var code = example.Snippet.Text ?? string.Empty;
        ui.Expect(code.Contains("OverflowButtonContent>") && code.Contains("OverflowButtonContentTemplate=") &&
                  code.Contains("OverflowButtonTheme=") && code.Contains("<PathIcon"),
            "The code tab must show the layout settings used by the demo.");

        void SelectHidden(string name, int number)
        {
            var button = More();
            ui.Click(button);
            var menu = (MenuFlyout)button.Flyout!;
            ui.Wait(() => menu.IsOpen, "More did not open.");
            var item = menu.Items.OfType<MenuItem>().Single(entry => Equals(entry.Header, name));
            ui.Wait(() => item.IsEffectivelyVisible && item.Bounds.Width > 0 && item.Bounds.Height > 0,
                $"{name} is not visible in More.");
            ui.Expect(item.Focus(NavigationMethod.Tab), $"Could not focus {name} in More.");
            ui.Window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
            ui.Window.KeyRelease(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "\r");
            ui.Wait(() => !menu.IsOpen && Equals(shell.SelectedSection?.Header, name) &&
                          ui.Has($"Section {number} of 9"), $"Choosing {name} did not open its page.");
        }
    }

    private static void SwitchMenu(DemoProbe ui, AppShell shell, params (int Width, NavigationMenu Menu)[] rules)
    {
        var page = shell.SelectedSection!.CurrentPage;
        foreach (var (width, menu) in rules)
        {
            ui.Click(width.ToString());
            ui.Wait(() => shell.NavigationMenu == menu && shell.Bounds.Width == width,
                $"Expected {menu} at {width} DIP.");
            ui.Expect(shell.SelectedSection.CurrentPage == page, "Layout replaced the current page.");
        }
    }

    private static void VerifySearch(RecipeId id, DemoProbe ui, DrawerPage search)
    {
        switch (id)
        {
            case RecipeId.Motion:
                ui.Expect(Drawer.GetTransition(search) is KeyFrameTransition, "Missing default animation.");
                ui.All<ComboBox>().Single().SelectedIndex = 1;
                ui.Wait(() => Drawer.GetTransition(search) is DrawerSlide, "Transition did not change.");
                break;
            case RecipeId.ContentShade:
                ui.Click(ui.All<CheckBox>().Single(box => Equals(box.Content, "Dim the header too")));
                ui.Wait(() => Drawer.GetBackdropScope(search) == DrawerBackdropScope.Shell,
                    "Header is outside the shade.");
                break;
            case RecipeId.Search:
                ui.Click(ui.All<CheckBox>().Single(box => Equals(box.Content, "Push content")));
                ui.Wait(() => search.DrawerLayoutBehavior == DrawerLayoutBehavior.Split, "Push mode did not activate.");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(id));
        }

        ui.Click("Search");
        ui.Wait(() => search.IsOpen && ui.Has("Flight search"), "Search drawer did not open.");
        ui.Enter(ui.All<TextBox>().Single(box => box.PlaceholderText == "Flight or city"), "5040");
        ui.Wait(() => ui.Has("1 match"), "Entering 5040 should leave only the Omsk flight.");
        ui.Click("Close");
        ui.Wait(() => !search.IsOpen, "Search did not close.");
    }

    private static void VerifyEdges(DemoProbe ui, AppShell shell)
    {
        void ClosePanel()
        {
            var panel = shell.Drawers.Single(drawer => drawer.IsOpen);
            var contents = (Control)panel.Drawer!;
            var close = contents.GetVisualDescendants().OfType<Button>()
                .Single(button => Equals(button.Content, "Close"));
            ui.Click(close);
            ui.Wait(() => !panel.IsOpen && !close.IsEffectivelyVisible, "The drawer did not close.");
        }

        ui.Click("Shortcuts");
        ui.Click(ui.All<Button>().Single(button =>
            button.Content is string flight && flight.StartsWith("FV ", StringComparison.Ordinal)));
        ui.Click("Flight details");
        ui.Wait(() => ui.Has("Boarding") && ui.All<TextBlock>().Any(label =>
                label.Text?.Contains("Moscow") == true && label.GetVisualAncestors().OfType<DrawerPage>().Any()),
            "The details drawer lost the selected flight.");
        ClosePanel();
        ui.Click("Notes");
        ui.Enter(ui.All<TextBox>().Single(box => box.AcceptsReturn), "Gate B");
        ClosePanel();
        ui.Click("Search");
        ui.Wait(() => ui.Has("Flight search"), "Top search drawer did not open.");
        ClosePanel();
        ui.Click("Notes");
        ui.Wait(() => ui.Has("Gate B"), "Saved note disappeared.");
    }
}
