namespace AppShell.Avalonia.SampleApp.Examples.PanelLabs;

using static Localization.Strings;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using Overlays.Hosting;
using Overlays.Results;
using global::Avalonia.Styling;
using Shell = global::AppShell.Avalonia.Controls.AppShell;
using Overlays.BottomSheets;
using Overlays.Dismissal;
using static PanelUi;

internal static class SheetLab
{
    internal static Control Create(RecipeId id, Shell shell, AppShellOverlayHost host, StackPanel body, Border frame)
    {
        host.ShowBottomSheetHandle = true;
        host.Resources["AppShell.Overlay.ScrimBrush"] = Brush.Parse("#60131A2F");
        host.Resources["AppShell.Overlay.BottomSheetHandleBrush"] = Brush.Parse("#AEB6C9");
        host.Resources["AppShell.Overlay.BottomSheetCornerRadius"] = new CornerRadius(18, 18, 0, 0);
        host.Resources["AppShell.Overlay.Padding"] = new Thickness(16, 8);
        if (id is RecipeId.SheetStops or RecipeId.Grip)
        {
            ConfigureStops(shell, host, body, id == RecipeId.Grip);
            return frame;
        }

        var favorites = false;
        var active = true;
        var files = new StackPanel();
        var summary = Label("");
        var folders = new[]
        {
            (Pick("Документы", "Documents"), 12, "15.01", true, true),
            (Pick("Изображения", "Pictures"), 48, "14.01", false, true),
            (Pick("Музыка", "Music"), 9, "12.01", true, true),
            (Pick("Видео", "Videos"), 5, "10.01", false, true),
            (Pick("Загрузки", "Downloads"), 21, "29.12", false, false),
            (Pick("Архив", "Archive"), 32, "18.11", true, false)
        };

        var open = ActionButton(Pick("Фильтры", "Filters"), ShowFilters, true);
        body.Children.Add(Pair(Pair(Folder(), Heading(Pick("Файлы", "Files")), "Auto,*"), open));
        body.Children.Add(summary);
        body.Children.Add(Label(id == RecipeId.SheetWidth
            ? Pick(
                "Задайте ширину внизу, выберите выравнивание и откройте «Фильтры». Меняйте ширину, пока панель открыта.",
                "Set a width below, choose an alignment and open Filters. Change the width while the sheet is open.")
            : Pick("Откройте «Фильтры», выберите «Избранное» и примените. Сравните число папок с выборкой «Все».",
                "Open Filters, select Favorites and apply. Compare the folder count with All.")));
        if (id == RecipeId.SheetWidth)
        {
            body.Children.Add(AlignmentPicker(host));
        }

        body.Children.Add(files);

        void Refresh()
        {
            files.Children.Clear();
            foreach (var (title, count, date, starred, recent) in folders)
            {
                if ((favorites && !starred) || (active && !recent))
                {
                    continue;
                }

                var caption = Label(title, 15);
                caption.FontWeight = FontWeight.SemiBold;
                var details = new StackPanel
                {
                    Spacing = 2,
                    Children = { caption, Label(Pick($"{count} шт.", $"{count} items"), 12) }
                };
                files.Children.Add(new Border
                {
                    Padding = new Thickness(0, 10),
                    BorderBrush = Brush.Parse("#E2E6F0"),
                    BorderThickness = new Thickness(0, 1, 0, 0),
                    Child = Pair(Pair(Folder(), details, "Auto,*"), Label(date, 13))
                });
            }

            var group = favorites ? Pick("Избранное", "Favorites") : Pick("Все папки", "All folders");
            var activity = active ? Pick("  ·  Только активные", "  ·  Active only") : "";
            summary.Text = $"{group}{activity}  ·  {files.Children.Count} {Pick("из", "of")} {folders.Length}";
        }

        async Task ShowFilters()
        {
            if (host.HasModal)
            {
                return;
            }

            var result = await shell.Session!.BottomSheets
                .ShowAsync<(bool Favorites, bool Active), (bool Favorites, bool Active)>(
                    (favorites, active), BuildFilters);
            if (result is OverlayResult<(bool Favorites, bool Active)>.Completed applied)
            {
                (favorites, active) = applied.Value;
                Refresh();
            }
        }

        Refresh();
        var settings = Settings(host, shell);
        var layout = new Grid { RowDefinitions = new RowDefinitions("*,Auto"), RowSpacing = 10 };
        Grid.SetRow(settings, 1);
        layout.Children.Add(frame);
        layout.Children.Add(settings);
        if (id == RecipeId.Filters)
        {
            host.Loaded += async (_, _) => await ShowFilters();
        }

        return layout;
    }

    private static Grid AlignmentPicker(AppShellOverlayHost host)
    {
        var alignments = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*"), ColumnSpacing = 6 };
        foreach (var (alignment, label) in new[]
                 {
                     (HorizontalAlignment.Left, Pick("Слева", "Left")),
                     (HorizontalAlignment.Center, Pick("По центру", "Center")),
                     (HorizontalAlignment.Right, Pick("Справа", "Right"))
                 })
        {
            var choice = ActionButton(label, () => host.BottomSheetHorizontalAlignment = alignment);
            choice.Padding = new Thickness(4);
            Grid.SetColumn(choice, alignments.Children.Count);
            alignments.Children.Add(choice);
        }

        return alignments;
    }

    private static PathIcon Folder() => new()
    {
        Width = 24,
        Height = 20,
        Foreground = Brush.Parse("#4836C7"),
        Data = Geometry.Parse("M1,3 H9 L12,6 H23 V21 H1 Z M2.5,4.5 V19.5 H21.5 V7.5 H11.4 L8.4,4.5 Z")
    };

    private static Control BuildFilters(
        OverlayContext<(bool Favorites, bool Active), (bool Favorites, bool Active)> context)
    {
        var favorite = context.Input.Favorites;
        var all = new Button { Content = Pick("Все", "All"), HorizontalAlignment = HorizontalAlignment.Stretch };
        var starred = new Button
            { Content = Pick("Избранное", "Favorites"), HorizontalAlignment = HorizontalAlignment.Stretch };

        void Select(bool selected)
        {
            favorite = selected;
            foreach (var button in new[] { all, starred })
            {
                var current = button == (selected ? starred : all);
                button.BorderBrush = Brush.Parse(current ? "#5542E9" : "#CBD1E3");
                button.Background = current ? Brush.Parse("#ECE9FF") : Brushes.White;
                button.Foreground = Brush.Parse(current ? "#4230CD" : "#242945");
            }
        }

        all.Click += (_, _) => Select(false);
        starred.Click += (_, _) => Select(true);
        Select(favorite);
        var active = Switch(context.Input.Active);
        var apply = ActionButton(Pick("Применить", "Apply"),
            () => context.Complete((favorite, active.IsChecked == true)), true);
        foreach (var button in new[] { all, starred, apply })
        {
            button.MinHeight = 34;
            button.Padding = new Thickness(8, 4);
        }

        var heading = Heading(Pick("Фильтры", "Filters"));
        heading.FontSize = 19;
        return new StackPanel
        {
            Spacing = 6,
            Children =
            {
                heading,
                Pair(all, starred, "*,*"),
                Pair(Label(Pick("Только активные", "Active only")), active),
                apply
            }
        };
    }

    private static ToggleSwitch Switch(bool enabled) => new()
    {
        IsChecked = enabled,
        OnContent = "",
        OffContent = "",
        MinHeight = 32,
        HorizontalAlignment = HorizontalAlignment.Right
    };

    private static Grid Settings(AppShellOverlayHost host, Shell shell)
    {
        var percent = Label("55%");
        var slider = SheetHeight.Create();

        void UpdateHeight()
        {
            percent.Text = $"{slider.Value:0}%";
            host.Resources["AppShell.Overlay.BottomSheetLength"] = host.Bounds.Height * slider.Value / 100;
        }

        host.SizeChanged += (_, _) => UpdateHeight();
        slider.ValueChanged += (_, _) => UpdateHeight();

        var maxWidth = new NumericUpDown
        {
            Minimum = 240, Maximum = 960, Increment = 40,
            Value = 480,
            Width = 166,
            Padding = new Thickness(8, 6),
            FormatString = "0"
        };
        maxWidth.ValueChanged += (_, _) =>
        {
            if (maxWidth.Value is >= 240 and <= 960)
            {
                host.MaxBottomSheetWidth = (double)maxWidth.Value.Value;
            }
        };
        var handle = Switch(true);
        handle.IsCheckedChanged += (_, _) => host.ShowBottomSheetHandle = handle.IsChecked == true;
        var back = Switch(true);
        back.IsCheckedChanged += (_, _) => shell.BottomSheets.DismissOn = back.IsChecked == true
            ? ModalDismissal.All
            : ModalDismissal.All & ~ModalDismissal.Back;
        var dimensions = new StackPanel
        {
            Spacing = 4,
            Children =
            {
                Pair(Label(Pick("Высота", "Height")), Pair(slider, percent), "72,*"),
                Pair(Label(Pick("Макс. ширина", "Max width")), maxWidth)
            }
        };
        var options = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                Pair(Label(Pick("Ручка", "Handle")), handle),
                Pair(Label(Pick("Закрыть по Back", "Close on Back")), back)
            }
        };
        var settings = Pair(dimensions, options, "*,*");
        settings.Margin = new Thickness(6, 0);
        settings.ColumnSpacing = 28;
        settings.SizeChanged += (_, _) =>
        {
            var narrow = settings.Bounds.Width < 596;
            if (Grid.GetRow(options) == (narrow ? 1 : 0))
            {
                return;
            }

            settings.ColumnDefinitions = new ColumnDefinitions(narrow ? "*" : "*,*");
            settings.RowDefinitions = new RowDefinitions(narrow ? "Auto,Auto" : "Auto");
            Grid.SetColumn(options, narrow ? 0 : 1);
            Grid.SetRow(options, narrow ? 1 : 0);
        };
        return settings;
    }

    private static void ConfigureStops(Shell shell, AppShellOverlayHost host, StackPanel body, bool grip)
    {
        if (grip)
        {
            host.BottomSheetHandleTheme = new ControlTheme(typeof(Border))
            {
                Setters =
                {
                    new Setter(Border.BackgroundProperty, Brush.Parse("#5146E0")),
                    new Setter(Border.CornerRadiusProperty, new CornerRadius(3)),
                    new Setter(Layoutable.WidthProperty, 72d),
                    new Setter(Layoutable.HeightProperty, 6d),
                    new Setter(Layoutable.HorizontalAlignmentProperty, HorizontalAlignment.Center),
                    new Setter(Layoutable.MarginProperty, new Thickness(0, 0, 0, 10))
                }
            };
        }

        var status = Label(grip
            ? Pick("Нажмите «Показать маршрут». Потяните синюю ручку вверх или вниз, затем выберите остановку.",
                "Select Show route. Drag the blue handle up or down, then choose a stop.")
            : Pick("Нажмите «Показать маршрут». Смените высоту с 25% на 90% и выберите остановку.",
                "Select Show route. Switch from 25% to 90%, then choose a stop."));
        var selected = Label(Pick("Остановка не выбрана", "No stop selected"), 17);
        var detents = new BottomSheetDetents([0.25, 0.55, 0.90], 1);
        body.Children.Add(Heading(Pick("Остановки", "Stops")));
        body.Children.Add(status);
        body.Children.Add(ActionButton(Pick("Показать маршрут", "Show route"), async () =>
        {
            var result = await shell.Session!.BottomSheets.ShowAsync<string, string>(selected.Text ?? "", context =>
            {
                var stops = new StackPanel { Spacing = 8 };
                var heights = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*"), ColumnSpacing = 6 };
                for (var index = 0; index < detents.Fractions.Count; index++)
                {
                    var position = index;
                    var size = ActionButton($"{detents.Fractions[index] * 100:0}%", async () =>
                    {
                        if (context.BottomSheet is { } sheet)
                        {
                            await sheet.TrySetDetentAsync(position);
                        }
                    });
                    Grid.SetColumn(size, index);
                    heights.Children.Add(size);
                }

                if (grip)
                {
                    stops.Children.Add(Label(Pick("Потяните за синюю линию или нажмите ↑ и ↓ на ручке.",
                        "Drag the blue line or focus the handle and press ↑ or ↓.")));
                }

                stops.Children.Add(heights);
                stops.Children.Add(Heading(Pick("Выберите остановку", "Choose a stop")));
                foreach (var place in new[]
                         {
                             Pick("Вокзал", "Station"), Pick("Сквер", "Town square"), Pick("Музей", "Museum"),
                             Pick("Набережная", "Quay"), Pick("Стадион", "Stadium"), Pick("Парк", "Park"),
                             Pick("Театр", "Theater"), Pick("Университет", "University")
                         })
                {
                    stops.Children.Add(ActionButton(place, () => context.Complete(place)));
                }

                stops.Children.Add(ActionButton(Pick("Отмена", "Cancel"), context.Cancel));
                return stops;
            }, detents);
            if (result is OverlayResult<string>.Completed saved)
            {
                selected.Text = Pick($"Остановка  ·  {saved.Value}", $"Stop  ·  {saved.Value}");
            }
        }, true));
        body.Children.Add(Preview(selected));
    }
}
