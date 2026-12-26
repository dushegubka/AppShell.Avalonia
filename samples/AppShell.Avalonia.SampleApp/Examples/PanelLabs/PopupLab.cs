namespace AppShell.Avalonia.SampleApp.Examples.PanelLabs;

using static Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using Overlays.Hosting;
using Overlays.Results;
using Navigation.Session;
using Overlays.Modals;
using Overlays.Popups;
using static PanelUi;

internal static class PopupLab
{
    internal static void Configure(RecipeId id, AppShellSession session, StackPanel body)
    {
        switch (id)
        {
            case RecipeId.RowPopup:
                ConfigureProducts(session, body);
                break;
            case RecipeId.LostAnchor:
                ConfigureFilter(session, body);
                break;
            default:
                ConfigurePalette(session, body, id == RecipeId.PopupSwap);
                break;
        }
    }

    private static void ConfigureProducts(AppShellSession session, StackPanel body)
    {
        var list = new StackPanel { Spacing = 12 };
        var recap = Label(Pick("Нажмите цену, чтобы её изменить.", "Select a price to edit it."));
        var sort = ActionButton(Pick("По цене", "Sort by price"), () =>
        {
            var ordered = list.Children.OrderBy(row => (decimal)row.Tag!).ToArray();
            list.Children.Clear();
            list.Children.AddRange(ordered);
        });
        body.Children.Add(Pair(Heading(Pick("Товары", "Products")), sort));
        body.Children.Add(list);
        body.Children.Add(recap);

        void AddProduct(int id, string name, decimal amount)
        {
            var anchor = new PopupAnchorId($"price-{id}");
            var change = new Button { Content = $"{amount} ₽", MinWidth = 94 };
            AppShellOverlayHost.SetPopupAnchor(change, anchor);
            var row = Pair(Label(name, 16), change);
            row.Tag = amount;
            list.Children.Add(row);
            change.Click += async (_, _) =>
            {
                var result = await session.Popups.ShowAsync<decimal, decimal>(anchor, (decimal)row.Tag!, context =>
                {
                    var price = new NumericUpDown
                    {
                        Minimum = 1, Maximum = 99999, Increment = 10, Value = context.Input, FormatString = "0"
                    };
                    var apply = ActionButton(Pick("Сохранить", "Save"),
                        () => context.Complete(price.Value ?? context.Input), true);
                    price.ValueChanged += (_, _) => apply.IsEnabled = price.Value is >= 1 and <= 99999;
                    return new StackPanel
                    {
                        Width = 205,
                        Spacing = 10,
                        Children =
                        {
                            Heading(name), Label(Pick($"Цена, ₽  ·  {anchor.Value}", $"Price, ₽  ·  {anchor.Value}")),
                            price, apply
                        }
                    };
                });
                if (result is OverlayResult<decimal>.Completed saved)
                {
                    row.Tag = saved.Value;
                    change.Content = $"{saved.Value} ₽";
                    recap.Text = $"{name}  ·  {saved.Value} ₽";
                }
            };
        }

        AddProduct(42, Pick("Термос", "Thermos"), 1290);
        AddProduct(17, Pick("Блокнот", "Notebook"), 320);
        AddProduct(68, Pick("Рюкзак", "Backpack"), 2850);
        AddProduct(25, Pick("Фонарик", "Flashlight"), 790);
    }

    private static void ConfigureFilter(AppShellSession session, StackPanel body)
    {
        var anchor = new PopupAnchorId("filter");
        var display = new ModalPresentation.AnchoredAdaptive(anchor, 280, ModalPlacement.BottomSheet,
            FallbackOnAnchorLoss: true);
        var value = Label(Pick("Городские прогулки", "City walks"), 17);
        var open = new Button { Content = Pick("Изменить фильтр", "Edit filter"), Classes = { "primary" } };
        AppShellOverlayHost.SetPopupAnchor(open, anchor);
        open.Click += async (_, _) =>
        {
            var result = await session.Modals.ShowAsync<string, string>(value.Text ?? "", context =>
            {
                var hide = ActionButton(Pick("Убрать кнопку фильтра", "Hide filter button"),
                    () => open.IsVisible = false);
                hide.Click += (_, _) => hide.IsVisible = false;
                return Editor(context, Pick("Фильтр", "Filter"),
                    Pick("Введите текст и скройте кнопку на странице.", "Type some text, then hide the filter button."),
                    hide);
            }, display);
            open.IsVisible = true;
            if (result is OverlayResult<string>.Completed saved)
            {
                value.Text = saved.Value;
            }
        };
        body.Children.Add(Heading(Pick("Подборка", "Collection")));
        body.Children.Add(value);
        body.Children.Add(open);
    }

    private static void ConfigurePalette(AppShellSession session, StackPanel body, bool swap)
    {
        var name = new PopupAnchorId("name");
        var color = new PopupAnchorId("color");
        var title = Heading(Pick("Маршрут", "Route"));
        var status = Label("");
        var swatch = new Border
        {
            Background = Brush.Parse("#4F46E5"), Height = 68, CornerRadius = new CornerRadius(10)
        };
        var colorButton = ActionButton(Pick("Выбрать цвет", "Choose color"), ChooseColor, true);
        AppShellOverlayHost.SetPopupAnchor(colorButton, color);

        async Task ChooseColor()
        {
            var result = await session.Popups.ShowAsync<string, string>(color, Pick("Цвет", "Color"), context =>
            {
                var palette = new StackPanel { Spacing = 8, Width = 175, Children = { Heading(context.Input) } };
                foreach (var (label, hex) in new[]
                         {
                             (Pick("Индиго", "Indigo"), "#4F46E5"), (Pick("Мята", "Mint"), "#0F927C"),
                             (Pick("Коралл", "Coral"), "#DA5367")
                         })
                {
                    var button = ActionButton(label, () => context.Complete(hex));
                    button.Background = Brush.Parse(hex);
                    button.Foreground = Brushes.White;
                    palette.Children.Add(button);
                }

                return palette;
            });
            if (result is OverlayResult<string>.Completed picked)
            {
                swatch.Background = Brush.Parse(picked.Value);
                status.Text = Pick($"Выбран цвет {picked.Value}", $"Color set to {picked.Value}");
            }
            else if (result is OverlayResult<string>.Closed { Reason: OverlayDismissal.AnchorUnavailable })
            {
                status.Text = Pick("Кнопка цвета скрыта. Палитра недоступна.",
                    "The color button is hidden. The palette has no anchor.");
            }
        }

        body.Children.Add(title);
        body.Children.Add(swatch);
        if (swap)
        {
            var editor = new Button { Content = Pick("Изменить название", "Edit title") };
            AppShellOverlayHost.SetPopupAnchor(editor, name);
            editor.Click += async (_, _) =>
            {
                var result = await session.Popups.ShowAsync<string, string>(name, title.Text ?? "", context =>
                    Editor(context, Pick("Название", "Title"),
                        Pick("Палитра откроется без сохранения названия.",
                            "Switching to the palette discards the draft title."),
                        ActionButton(Pick("Перейти к цвету", "Switch to color"), ChooseColor)));
                if (result is OverlayResult<string>.Completed saved)
                {
                    title.Text = saved.Value;
                    status.Text = Pick("Название сохранено", "Title saved");
                }
                else if (colorButton.IsVisible)
                {
                    status.Text = Pick("Название осталось прежним", "The original title was kept");
                }
            };
            var visible = new CheckBox
                { Content = Pick("Показывать кнопку цвета", "Show color button"), IsChecked = true };
            visible.IsCheckedChanged += (_, _) => colorButton.IsVisible = visible.IsChecked == true;
            body.Children.Add(visible);
            body.Children.Add(editor);
        }
        else
        {
            var move = ActionButton(Pick("Переместить кнопку", "Move button"), () => colorButton.HorizontalAlignment =
                colorButton.HorizontalAlignment == HorizontalAlignment.Right
                    ? HorizontalAlignment.Left
                    : HorizontalAlignment.Right);
            body.Children.Add(move);
        }

        colorButton.HorizontalAlignment = HorizontalAlignment.Left;
        body.Children.Add(colorButton);
        body.Children.Add(status);
    }
}
