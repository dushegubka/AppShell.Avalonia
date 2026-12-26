namespace AppShell.Avalonia.SampleApp.Examples.MenuLabs;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.SampleApp.Views.Catalog;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static MenuLabsFactory;
using Path = global::Avalonia.Controls.Shapes.Path;

internal static class OverflowExample
{
    internal static Control Create(AppShell shell)
    {
        var resources = new OverflowLayouts();
        string[] keys = ["LabeledButton", "IconButton", "TextButton"];
        var styles = new FilterTabs(Pick("Иконка + текст", "Icon + text"), Pick("Иконка", "Icon"), Pick("Текст", "Text"));
        shell.Resources["AppShell.NavigationOverflowLabel"] = Pick("Ещё", "More");
        shell.NavigationLayouts.Add((NavigationLayout)resources[keys[0]]!);
        styles.SelectionChanged += (_, _) =>
            shell.NavigationLayouts[0] = (NavigationLayout)resources[keys[styles.SelectedIndex]]!;
        AddSections(shell, (IDataTemplate)resources["SectionIcon"]!);

        var widths = new FilterTabs("300", "390", "480", Pick("Авто", "Auto"));
        double[] limits = [300, 390, 480, double.PositiveInfinity];
        widths.SelectionChanged += (_, _) => shell.MaxWidth = limits[widths.SelectedIndex];
        widths.Select(1);
        var controls = new StackPanel
        {
            Spacing = 8, MaxWidth = 400, Margin = new Thickness(12, 14, 12, 0),
            Children = { Options(styles), Options(widths) }
        };
        DockPanel.SetDock(controls, Dock.Top);
        shell.MaxHeight = 340;
        shell.Background = Brushes.Transparent;
        return new DockPanel
        {
            Background = Brush.Parse("#F6F7FC"),
            Children = { controls, shell }
        };
    }

    private static Border Options(FilterTabs tabs) => new()
    {
        Background = Brushes.White, BorderBrush = Brush.Parse("#E2E4F0"), BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(14), Padding = new Thickness(3), Child = tabs
    };

    private static void AddSections(AppShell shell, IDataTemplate iconTemplate)
    {
        (string Name, string Icon)[] items =
        [
            (Pick("Лента", "Feed"), "M2 3 H22 V10 H2 Z M2 14 H10 V22 H2 Z M14 14 H22 M14 19 H22"),
            (Pick("Задачи", "Tasks"), "M3 5 L6 8 11 2 M15 5 H22 M3 17 L6 20 11 14 M15 17 H22"),
            (Pick("Почта", "Mail"), "M2 4 H22 V20 H2 Z M2 5 L12 13 22 5"),
            (Pick("Проекты", "Projects"), "M2 20 V4 H10 L13 7 H22 V20 Z M2 10 H22"),
            (Pick("Счета", "Billing"), "M4 22 V2 H20 V22 L16 19 12 22 8 19 Z M8 7 H16 M8 12 H13"),
            (Pick("Команда", "Team"), "M2 21 C2 12 16 12 16 21 M5 7 A4 4 0 1 1 13 7 A4 4 0 1 1 5 7 M17 4 Q23 8 17 11 M18 15 Q22 16 22 21"),
            (Pick("Файлы", "Files"), "M5 2 H14 L20 8 V22 H5 Z M14 2 V8 H20 M9 13 H16 M9 17 H14"),
            (Pick("Архив", "Archive"), "M2 3 H22 V8 H2 Z M4 8 V21 H20 V8 M9 12 H15"),
            (Pick("Профиль", "Profile"), "M7 7 A5 5 0 1 1 17 7 A5 5 0 1 1 7 7 M3 22 C3 12 21 12 21 22")
        ];

        for (var index = 0; index < items.Length; index++)
        {
            var (name, icon) = items[index];
            var geometry = Geometry.Parse(icon);
            var position = Pick($"Раздел {index + 1} из {items.Length}", $"Section {index + 1} of {items.Length}");
            var section = AddSection(shell, $"item-{index}", name, Preview(name, position, geometry));
            section.Icon = geometry;
            section.IconTemplate = iconTemplate;
        }
    }

    private static Control Preview(string name, string position, Geometry geometry)
    {
        var icon = new Path
        {
            Data = geometry, Width = 26, Height = 26, Stretch = Stretch.Uniform,
            Stroke = Brush.Parse("#5037D5"), StrokeThickness = 1.8,
            StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        var tile = new Border
        {
            Child = icon, Width = 56, Height = 56, CornerRadius = new CornerRadius(18),
            Background = Brush.Parse("#E8E6FF")
        };
        var labels = new StackPanel
        {
            Spacing = 2, VerticalAlignment = VerticalAlignment.Center,
            Children = { Label(name, 22), Label(position, 13) }
        };
        return new StackPanel
        {
            Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center,
            Spacing = 14, Margin = new Thickness(8, 24), Children = { tile, labels }
        };
    }
}
