namespace AppShell.Avalonia.SampleApp.Examples.Expert.WorkspaceIde;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static IdeSurface;

internal sealed class WorkspaceIdeDemo : UserControl, IAsyncDisposable
{
    private readonly IdeWorkspace _shop = new(Pick("Магазин", "Shop"), Pick("Летняя распродажа", "Summer sale"));
    private readonly IdeWorkspace _blog = new(Pick("Блог", "Blog"), Pick("Путевые заметки", "Travel notes"));

    internal WorkspaceIdeDemo()
    {
        var shop = new Button { Content = Pick("Магазин", "Shop") };
        var blog = new Button { Content = Pick("Блог", "Blog") };
        shop.Click += (_, _) => Select(true);
        blog.Click += (_, _) => Select(false);
        var selector = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 10 };
        var actions = Pair(shop, blog);
        Grid.SetColumn(actions, 1);
        selector.Children.Add(Label(Pick("Проект", "Project"), 16));
        selector.Children.Add(actions);
        var pages = new Grid { Children = { _shop, _blog } };
        Grid.SetRow(pages, 1);
        Content = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            RowSpacing = 8,
            Margin = new Thickness(12),
            Background = Brushes.White,
            Children = { selector, pages }
        };
        Select(true);

        void Select(bool useShop)
        {
            _shop.IsVisible = useShop;
            _blog.IsVisible = !useShop;
            shop.Classes.Set("primary", useShop);
            blog.Classes.Set("primary", !useShop);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _shop.DisposeAsync();
        await _blog.DisposeAsync();
    }
}
