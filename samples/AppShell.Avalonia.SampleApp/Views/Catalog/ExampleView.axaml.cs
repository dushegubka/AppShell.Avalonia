using AppShell.Avalonia.SampleApp.Catalog;
using AppShell.Avalonia.SampleApp.Examples;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Input.Platform;
using static AppShell.Avalonia.SampleApp.Localization.Strings;

namespace AppShell.Avalonia.SampleApp.Views.Catalog;

internal sealed partial class ExampleView : UserControl, IAsyncDisposable
{
    private readonly Recipe _item;
    private readonly bool _gallery;
    private bool _csharp;

    internal ExampleView(Handbook book, Recipe item, bool gallery, bool showCode = false)
    {
        InitializeComponent();
        _item = item;
        _gallery = gallery;
        _csharp = string.IsNullOrWhiteSpace(item.Xaml);
        Breadcrumb.Text = (gallery ? Pick("Галерея", "Gallery") : Pick("Рецепты", "Recipes")) + "  /  " + item.Group;
        Caption.Text = item.Title;
        Instruction.Text = item.CanRun ? item.Hint : item.PlatformMessage;
        FirstTab.IsEnabled = item.CanRun;
        Description.Text = item.Description;
        Explanation.Text = item.Explanation;
        DetailsTitle.Text = Pick("Как это работает", "How it works");
        OpenDemo.Content = Pick("Открыть демо", "Open demo");
        FirstTab.Content = item.CanRun ? Pick("Демо", "Demo") : "Windows";
        SecondTab.Content = Pick("Код", "Code");
        ThirdTab.Content = Pick("Разбор", "Details");
        Languages.IsVisible = !_csharp && !string.IsNullOrWhiteSpace(item.Code);
        LanguageName.IsVisible = !Languages.IsVisible;
        LanguageName.Text = _csharp ? "C#" : "XAML";
        LabelIcon(ReturnButton, Pick("Назад", "Back"));
        LabelIcon(ResetButton, Pick("Сбросить демо", "Reset demo"));
        LabelIcon(ExpandButton, Pick("Развернуть демо", "Expand demo"));
        LabelIcon(CollapseButton, Pick("Свернуть демо", "Collapse demo"));
        SetFavorite(book.IsSaved(item.Id));
        SaveButton.Click += (_, _) => SetFavorite(book.Toggle(item.Id));
        ReturnButton.Click += (_, _) =>
        {
            SetExpanded(false);
            BackRequested?.Invoke(this, EventArgs.Empty);
        };
        ResetButton.Click += async (_, _) =>
        {
            var previous = Demo.Content;
            Demo.Content = RecipeFactory.Create(item.Id);
            await ReleaseAsync(previous);
        };
        ExpandButton.Click += (_, _) => SetExpanded(true);
        CollapseButton.Click += (_, _) => SetExpanded(false);
        FirstTab.Click += (_, _) => SelectTab(FirstTab);
        SecondTab.Click += (_, _) => SelectTab(SecondTab);
        ThirdTab.Click += (_, _) => SelectTab(ThirdTab);
        Markup.Click += (_, _) => ShowSource(false);
        CSharp.Click += (_, _) => ShowSource(true);
        CopyButton.Click += async (_, _) => await CopyAsync();
        OpenDemo.Click += (_, _) => SelectTab(FirstTab);
        SizeChanged += (_, args) => Adapt(args.NewSize);
        SelectTab(showCode ? SecondTab : item.CanRun ? FirstTab : ThirdTab);
    }

    public event EventHandler? BackRequested;

    internal event Action<bool>? ExpandedChanged;

    private static void LabelIcon(Button button, string label)
    {
        AutomationProperties.SetName(button, label);
        ToolTip.SetTip(button, label);
    }

    private void SetFavorite(bool saved)
    {
        FavoriteIcon.Data = Geometry.Parse(_gallery
            ? "M11,1 L14,8 22,9 16,15 17,22 11,18 4,22 6,15 1,9 8,8 Z"
            : "M3,1 H18 V21 L10.5,16 3,21 Z");
        FavoriteIcon.Fill = saved ? FavoriteIcon.Stroke : null;
        LabelIcon(SaveButton, saved
            ? Pick("Удалить из избранного", "Remove from favorites")
            : Pick("Добавить в избранное", "Add to favorites"));
    }

    private void SelectTab(Button tab)
    {
        if (tab == FirstTab)
        {
            if (!_item.CanRun)
            {
                return;
            }

            Demo.Content ??= RecipeFactory.Create(_item.Id);
        }

        FirstTab.Classes.Set("current", tab == FirstTab);
        SecondTab.Classes.Set("current", tab == SecondTab);
        ThirdTab.Classes.Set("current", tab == ThirdTab);
        Frame.IsVisible = tab == FirstTab;
        Details.IsVisible = tab == ThirdTab;
        Source.IsVisible = tab == SecondTab;
        if (Source.IsVisible)
        {
            ShowSource(_csharp);
        }

        Adapt(Bounds.Size);
    }

    private void ShowSource(bool csharp)
    {
        _csharp = csharp;
        Markup.Classes.Set("primary", !csharp);
        CSharp.Classes.Set("primary", csharp);
        Snippet.Text = csharp ? _item.Code : _item.Xaml;
        CodeScroll.Offset = default;
        CopyButton.Content = Pick("Копировать", "Copy");
    }

    internal void SetExpanded(bool expanded)
    {
        if (CollapseButton.IsVisible == expanded)
        {
            return;
        }

        Toolbar.IsVisible = Caption.IsVisible = !expanded;
        CollapseButton.IsVisible = expanded;
        Adapt(Bounds.Size);
        ExpandedChanged?.Invoke(expanded);
    }

    private void Adapt(Size size)
    {
        var narrow = size.Width < 580;
        var compact = narrow || size.Height < 510;
        var expanded = CollapseButton.IsVisible;
        Page.Margin = expanded ? default :
            compact ? new Thickness(8, 2, 8, 8) : new Thickness(24, 10, 24, 20);
        Heading.Spacing = compact ? 2 : 7;
        Caption.FontSize = compact ? 20 : 29;
        Caption.LetterSpacing = compact ? -0.3 : -0.7;
        Instruction.FontSize = compact ? 14 : 16;
        Instruction.LineHeight = compact ? 18 : 22;
        Intro.MaxHeight = Math.Max(56, size.Height * 0.38);
        Tabs.Width = Math.Clamp(size.Width - Page.Margin.Left - Page.Margin.Right - 80, 0, 330);
        ResetButton.IsVisible = Frame.IsVisible;
        ExpandButton.IsVisible = Frame.IsVisible && !expanded;
        OpenDemo.IsVisible = _item.CanRun && !Frame.IsVisible && size.Height >= 490 && narrow;
    }

    public ValueTask DisposeAsync()
    {
        var current = Demo.Content;
        Demo.Content = null;
        return ReleaseAsync(current);
    }

    private static ValueTask ReleaseAsync(object? demo)
    {
        if (demo is IAsyncDisposable asyncDisposable)
        {
            return asyncDisposable.DisposeAsync();
        }

        (demo as IDisposable)?.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task CopyAsync()
    {
        var snippet = Snippet.Text;
        try
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard is not null)
            {
                await clipboard.SetTextAsync(snippet ?? string.Empty);
                if (Snippet.Text == snippet)
                {
                    CopyButton.Content = Pick("Скопировано", "Copied");
                }

                return;
            }
        }
        catch (Exception)
        {
            // Clipboard access may be restricted by the browser.
        }

        CopyButton.Content = Pick("Нет доступа", "Unavailable");
        Snippet.SelectAll();
    }
}
