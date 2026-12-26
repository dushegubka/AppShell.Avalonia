namespace AppShell.Avalonia.SampleApp.Views.Catalog;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class FilterTabs : Grid
{
    internal int SelectedIndex { get; private set; }

    internal event EventHandler? SelectionChanged;

    internal FilterTabs(bool includeApi)
        : this(includeApi
            ? [Pick("Все", "All"), Pick("Примеры", "Examples"), Pick("Рецепты", "Recipes"), "API"]
            : [Pick("Все", "All"), Pick("Примеры", "Examples"), Pick("Рецепты", "Recipes")])
    {
    }

    internal FilterTabs(params string[] names)
    {
        foreach (var name in names)
        {
            var index = Children.Count;
            var button = new Button
            {
                Content = name, Padding = new Thickness(3, 5), FontSize = 14,
                VerticalAlignment = VerticalAlignment.Stretch, MinHeight = 44,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Center
            };
            ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            SetColumn(button, index);
            Children.Add(button);
            button.Click += (_, _) => { Select(index); };
        }

        SizeChanged += (_, e) =>
        {
            foreach (var child in Children.OfType<Button>())
            {
                child.FontSize = e.NewSize.Width < 350 && Children.Count > 4 ? 11 : e.NewSize.Width < 420 ? 12 : 14;
            }
        };
        Highlight();
    }

    internal void Select(int index)
    {
        if (index == SelectedIndex)
        {
            return;
        }

        SelectedIndex = index;
        Highlight();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Highlight()
    {
        foreach (var button in Children.OfType<Button>())
        {
            var selected = GetColumn(button) == SelectedIndex;
            button.Background = selected ? CatalogRows.Accent : Brushes.Transparent;
            button.Foreground = selected ? Brushes.White : CatalogRows.Ink;
            button.BorderThickness = new Thickness(0);
        }
    }
}
